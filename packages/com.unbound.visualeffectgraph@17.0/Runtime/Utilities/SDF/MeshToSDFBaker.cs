using System;
using System.Collections.Generic;
using UnityEngine.Rendering;

namespace UnityEngine.VFX.SDF
{
    public class MeshToSDFBaker : IDisposable
    {
        private Vector3 m_SizeBox;
        private Vector3 m_Center;
        private int m_MaxRes;
        private int m_SignPassesCount;
        private float m_Threshold;
        private float m_SdfOffset;
        private CommandBuffer m_Cmd;
        private bool m_OwnsCmd;
        private Vector3Int m_GridSize;
        private Vector3 m_ActualBoxSize;
        private RenderTexture m_SdfTexture;
        private RenderTexture m_TempTexture;
        private ComputeBuffer m_VertexBuffer;
        private ComputeBuffer m_IndexBuffer;
        private ComputeBuffer m_DistanceBuffer;
        private ComputeBuffer m_ParityBuffer;
        private readonly List<Vector3> m_ScratchVertices = new List<Vector3>();
        private readonly List<int> m_ScratchIndices = new List<int>();
        private readonly List<Vector3> m_MeshVertsScratch = new List<Vector3>();
        private readonly List<int> m_MeshTrisScratch = new List<int>();
        private List<Mesh> m_Meshes;
        private List<Matrix4x4> m_Transforms;
        private bool m_Disposed;

        public RenderTexture SdfTexture => m_SdfTexture;

        public MeshToSDFBaker(
            Vector3 sizeBox,
            Vector3 center,
            int maxRes,
            List<Mesh> meshes,
            List<Matrix4x4> transforms,
            int signPassesCount = 1,
            float threshold = 0.5f,
            float sdfOffset = 0.0f,
            CommandBuffer cmd = null)
        {
            m_Cmd = cmd;
            m_OwnsCmd = cmd == null;
            Reinit(sizeBox, center, maxRes, meshes, transforms, signPassesCount, threshold, sdfOffset);
        }

        public MeshToSDFBaker(
            Vector3 sizeBox,
            Vector3 center,
            int maxRes,
            Mesh mesh,
            int signPassesCount = 1,
            float threshold = 0.5f,
            float sdfOffset = 0.0f,
            CommandBuffer cmd = null)
        {
            m_Cmd = cmd;
            m_OwnsCmd = cmd == null;
            Reinit(sizeBox, center, maxRes, mesh, signPassesCount, threshold, sdfOffset);
        }

        public void Reinit(
            Vector3 sizeBox,
            Vector3 center,
            int maxRes,
            Mesh mesh,
            int signPassesCount = 1,
            float threshold = 0.5f,
            float sdfOffset = 0.0f)
        {
            var meshes = mesh != null ? new List<Mesh>(1) { mesh } : new List<Mesh>(0);
            var transforms = mesh != null ? new List<Matrix4x4>(1) { Matrix4x4.identity } : new List<Matrix4x4>(0);
            Reinit(sizeBox, center, maxRes, meshes, transforms, signPassesCount, threshold, sdfOffset);
        }

        public void Reinit(
            Vector3 sizeBox,
            Vector3 center,
            int maxRes,
            List<Mesh> meshes,
            List<Matrix4x4> transforms,
            int signPassesCount = 1,
            float threshold = 0.5f,
            float sdfOffset = 0.0f)
        {
            m_SizeBox = new Vector3(Mathf.Max(1e-4f, Mathf.Abs(sizeBox.x)), Mathf.Max(1e-4f, Mathf.Abs(sizeBox.y)), Mathf.Max(1e-4f, Mathf.Abs(sizeBox.z)));
            m_Center = center;
            m_MaxRes = Mathf.Clamp(maxRes, 1, 256);
            m_Meshes = meshes ?? new List<Mesh>();
            m_Transforms = transforms ?? new List<Matrix4x4>();
            m_SignPassesCount = Mathf.Clamp(signPassesCount, 0, 20);
            m_Threshold = Mathf.Clamp01(threshold);
            m_SdfOffset = sdfOffset;

            float maxDim = Mathf.Max(m_SizeBox.x, Mathf.Max(m_SizeBox.y, m_SizeBox.z));
            float voxelSize = maxDim / m_MaxRes;
            m_GridSize = new Vector3Int(
                Mathf.Max(1, Mathf.RoundToInt(m_SizeBox.x / voxelSize)),
                Mathf.Max(1, Mathf.RoundToInt(m_SizeBox.y / voxelSize)),
                Mathf.Max(1, Mathf.RoundToInt(m_SizeBox.z / voxelSize)));
            m_ActualBoxSize = new Vector3(
                m_GridSize.x * voxelSize,
                m_GridSize.y * voxelSize,
                m_GridSize.z * voxelSize);

            ReleaseTextures();
            var desc = new RenderTextureDescriptor(m_GridSize.x, m_GridSize.y, RenderTextureFormat.RHalf, 0)
            {
                dimension = TextureDimension.Tex3D,
                volumeDepth = m_GridSize.z,
                enableRandomWrite = true,
                msaaSamples = 1,
                useMipMap = false,
                autoGenerateMips = false,
            };
            m_SdfTexture = new RenderTexture(desc);
            m_SdfTexture.wrapMode = TextureWrapMode.Clamp;
            m_SdfTexture.filterMode = FilterMode.Bilinear;
            m_SdfTexture.Create();
        }

        public Vector3 GetActualBoxSize() => m_ActualBoxSize;

        public Vector3Int GetGridSize() => m_GridSize;

        public void BakeSDF()
        {
            if (m_Disposed || m_SdfTexture == null)
                return;

            var res = VFXRuntimeResources.runtimeResources;
            ComputeShader cs = res != null ? res.sdfRayMapCS : null;
            if (cs == null)
                return;

            if (!cs.HasKernel("ClearSdf") || !cs.HasKernel("AccumulateMeshSdf") || !cs.HasKernel("FinalizeSdf"))
                return;

            int clearKernel = cs.FindKernel("ClearSdf");
            int accumKernel = cs.FindKernel("AccumulateMeshSdf");
            int finalizeKernel = cs.FindKernel("FinalizeSdf");

            int voxelCount = m_GridSize.x * m_GridSize.y * m_GridSize.z;
            if (voxelCount <= 0)
                return;

            EnsureWorkingBuffers(voxelCount);
            int totalTriangles = UploadMeshGeometry();

            int gx = Mathf.Max(1, (m_GridSize.x + 3) / 4);
            int gy = Mathf.Max(1, (m_GridSize.y + 3) / 4);
            int gz = Mathf.Max(1, (m_GridSize.z + 3) / 4);

            CommandBuffer cmd = m_Cmd;
            bool executeLocally = false;
            if (cmd == null)
            {
                cmd = new CommandBuffer { name = "MeshToSDFBaker" };
                executeLocally = true;
            }

            cmd.SetComputeVectorParam(cs, "GridSize", new Vector4(m_GridSize.x, m_GridSize.y, m_GridSize.z, m_SdfOffset));
            cmd.SetComputeVectorParam(cs, "BoxCenter", m_Center);
            cmd.SetComputeVectorParam(cs, "BoxSize", m_ActualBoxSize);
            cmd.SetComputeIntParam(cs, "SignPassesCount", m_SignPassesCount);
            cmd.SetComputeFloatParam(cs, "Threshold", m_Threshold);

            cmd.SetComputeTextureParam(cs, clearKernel, "SdfTexture", m_SdfTexture);
            cmd.SetComputeBufferParam(cs, clearKernel, "DistanceBuffer", m_DistanceBuffer);
            cmd.SetComputeBufferParam(cs, clearKernel, "ParityBuffer", m_ParityBuffer);
            cmd.DispatchCompute(cs, clearKernel, gx, gy, gz);

            if (totalTriangles > 0 && m_VertexBuffer != null && m_IndexBuffer != null)
            {
                const int batchSize = 512;
                cmd.SetComputeBufferParam(cs, accumKernel, "DistanceBuffer", m_DistanceBuffer);
                cmd.SetComputeBufferParam(cs, accumKernel, "ParityBuffer", m_ParityBuffer);
                cmd.SetComputeBufferParam(cs, accumKernel, "VertexBuffer", m_VertexBuffer);
                cmd.SetComputeBufferParam(cs, accumKernel, "IndexBuffer", m_IndexBuffer);

                for (int triStart = 0; triStart < totalTriangles; triStart += batchSize)
                {
                    int triCount = Mathf.Min(batchSize, totalTriangles - triStart);
                    cmd.SetComputeIntParam(cs, "TriStart", triStart);
                    cmd.SetComputeIntParam(cs, "TriCount", triCount);
                    cmd.DispatchCompute(cs, accumKernel, gx, gy, gz);
                }

                cmd.SetComputeTextureParam(cs, finalizeKernel, "SdfTexture", m_SdfTexture);
                cmd.SetComputeBufferParam(cs, finalizeKernel, "DistanceBuffer", m_DistanceBuffer);
                cmd.SetComputeBufferParam(cs, finalizeKernel, "ParityBuffer", m_ParityBuffer);
                cmd.DispatchCompute(cs, finalizeKernel, gx, gy, gz);
            }

            if (executeLocally)
            {
                Graphics.ExecuteCommandBuffer(cmd);
                cmd.Dispose();
            }
        }

        private void EnsureWorkingBuffers(int voxelCount)
        {
            if (m_DistanceBuffer == null || !m_DistanceBuffer.IsValid() || m_DistanceBuffer.count != voxelCount)
            {
                m_DistanceBuffer?.Release();
                m_DistanceBuffer = new ComputeBuffer(voxelCount, sizeof(float));
            }
            int parityCount = Mathf.Max(1, voxelCount);
            if (m_ParityBuffer == null || !m_ParityBuffer.IsValid() || m_ParityBuffer.count != parityCount)
            {
                m_ParityBuffer?.Release();
                m_ParityBuffer = new ComputeBuffer(parityCount, sizeof(uint));
            }
        }

        private int UploadMeshGeometry()
        {
            m_ScratchVertices.Clear();
            m_ScratchIndices.Clear();

            if (m_Meshes == null || m_Meshes.Count == 0)
                return 0;

            for (int mi = 0; mi < m_Meshes.Count; mi++)
            {
                var mesh = m_Meshes[mi];
                if (mesh == null || !mesh.isReadable)
                    continue;

                Matrix4x4 xform = (m_Transforms != null && mi < m_Transforms.Count)
                    ? m_Transforms[mi]
                    : Matrix4x4.identity;

                m_MeshVertsScratch.Clear();
                mesh.GetVertices(m_MeshVertsScratch);
                if (m_MeshVertsScratch.Count == 0)
                    continue;

                int baseVertex = m_ScratchVertices.Count;
                for (int vi = 0; vi < m_MeshVertsScratch.Count; vi++)
                    m_ScratchVertices.Add(xform.MultiplyPoint3x4(m_MeshVertsScratch[vi]));

                int subCount = mesh.subMeshCount;
                for (int si = 0; si < subCount; si++)
                {
                    m_MeshTrisScratch.Clear();
                    mesh.GetTriangles(m_MeshTrisScratch, si);
                    for (int ti = 0; ti + 2 < m_MeshTrisScratch.Count; ti += 3)
                    {
                        m_ScratchIndices.Add(baseVertex + m_MeshTrisScratch[ti]);
                        m_ScratchIndices.Add(baseVertex + m_MeshTrisScratch[ti + 1]);
                        m_ScratchIndices.Add(baseVertex + m_MeshTrisScratch[ti + 2]);
                    }
                }
            }

            int triCount = m_ScratchIndices.Count / 3;
            if (triCount == 0 || m_ScratchVertices.Count == 0)
                return 0;

            if (m_VertexBuffer == null || !m_VertexBuffer.IsValid() || m_VertexBuffer.count < m_ScratchVertices.Count)
            {
                m_VertexBuffer?.Release();
                m_VertexBuffer = new ComputeBuffer(m_ScratchVertices.Count, sizeof(float) * 3);
            }
            m_VertexBuffer.SetData(m_ScratchVertices);

            if (m_IndexBuffer == null || !m_IndexBuffer.IsValid() || m_IndexBuffer.count < m_ScratchIndices.Count)
            {
                m_IndexBuffer?.Release();
                m_IndexBuffer = new ComputeBuffer(m_ScratchIndices.Count, sizeof(uint));
            }
            m_IndexBuffer.SetData(m_ScratchIndices);

            return triCount;
        }

#if UNITY_EDITOR
        public void SaveToAsset(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath) || m_SdfTexture == null)
                return;

            int voxelCount = m_GridSize.x * m_GridSize.y * m_GridSize.z;
            if (voxelCount <= 0)
                return;

            var tex3d = new Texture3D(m_GridSize.x, m_GridSize.y, m_GridSize.z, TextureFormat.RHalf, false);
            tex3d.wrapMode = TextureWrapMode.Clamp;
            tex3d.filterMode = FilterMode.Bilinear;

            var res = VFXRuntimeResources.runtimeResources;
            ComputeShader cs = res != null ? res.sdfRayMapCS : null;
            if (cs != null && cs.HasKernel("ReadbackSdf"))
            {
                var readbackBuf = new ComputeBuffer(voxelCount, sizeof(float));
                var cmd = new CommandBuffer { name = "MeshToSDFBaker.Readback" };
                try
                {
                    int rbKernel = cs.FindKernel("ReadbackSdf");
                    int gx = Mathf.Max(1, (m_GridSize.x + 3) / 4);
                    int gy = Mathf.Max(1, (m_GridSize.y + 3) / 4);
                    int gz = Mathf.Max(1, (m_GridSize.z + 3) / 4);
                    cmd.SetComputeVectorParam(cs, "GridSize", new Vector4(m_GridSize.x, m_GridSize.y, m_GridSize.z, m_SdfOffset));
                    cmd.SetComputeTextureParam(cs, rbKernel, "SdfTexture", m_SdfTexture);
                    cmd.SetComputeBufferParam(cs, rbKernel, "ReadbackBuffer", readbackBuf);
                    cmd.DispatchCompute(cs, rbKernel, gx, gy, gz);
                    Graphics.ExecuteCommandBuffer(cmd);

                    var floats = new float[voxelCount];
                    readbackBuf.GetData(floats);
                    var colors = new Color[voxelCount];
                    for (int i = 0; i < voxelCount; i++)
                        colors[i] = new Color(floats[i], 0f, 0f, 1f);
                    tex3d.SetPixels(colors);
                    tex3d.Apply(false, false);
                }
                finally
                {
                    cmd.Dispose();
                    readbackBuf.Release();
                }
            }

            UnityEditor.AssetDatabase.CreateAsset(tex3d, assetPath);
            UnityEditor.AssetDatabase.SaveAssets();
        }
#endif

        private void ReleaseTextures()
        {
            if (m_SdfTexture != null)
            {
                m_SdfTexture.Release();
                if (Application.isPlaying)
                    Object.Destroy(m_SdfTexture);
                else
                    Object.DestroyImmediate(m_SdfTexture);
                m_SdfTexture = null;
            }
            if (m_TempTexture != null)
            {
                m_TempTexture.Release();
                if (Application.isPlaying)
                    Object.Destroy(m_TempTexture);
                else
                    Object.DestroyImmediate(m_TempTexture);
                m_TempTexture = null;
            }
            m_VertexBuffer?.Release();
            m_VertexBuffer = null;
            m_IndexBuffer?.Release();
            m_IndexBuffer = null;
            m_DistanceBuffer?.Release();
            m_DistanceBuffer = null;
            m_ParityBuffer?.Release();
            m_ParityBuffer = null;
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;
            ReleaseTextures();
            if (m_OwnsCmd && m_Cmd != null)
            {
                m_Cmd.Dispose();
                m_Cmd = null;
            }
        }
    }
}
