// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.Polybrush
{
    [Serializable]
    internal class PolyMesh
    {
        internal struct BlendShapeFrame
        {
            internal string name;
            internal float weight;
            internal Vector3[] deltaVertices;
            internal Vector3[] deltaNormals;
            internal Vector3[] deltaTangents;
        }

        [SerializeField]
        internal string name = "";

        [SerializeField]
        internal Vector3[] vertices;

        [SerializeField]
        internal Vector3[] normals;

        [SerializeField]
        internal Color[] colors;

        [SerializeField]
        internal Vector4[] tangents;

        [SerializeField]
        internal List<Vector4> uv0;

        [SerializeField]
        internal List<Vector4> uv1;

        [SerializeField]
        internal List<Vector4> uv2;

        [SerializeField]
        internal List<Vector4> uv3;

        [SerializeField]
        private int[] m_Triangles;

        [SerializeField]
        private SubMesh[] m_SubMeshes;

        [SerializeField]
        private Mesh m_Mesh;

        [NonSerialized]
        private List<BlendShapeFrame> m_BlendShapeFrames;

        [NonSerialized]
        private ComputeBuffer m_VertexBuffer;

        [NonSerialized]
        private ComputeBuffer m_TriangleBuffer;

        [NonSerialized]
        internal bool ownsMesh;

        [NonSerialized]
        private int m_GeometryVersion;

        internal Mesh mesh => m_Mesh;

        internal int vertexCount => vertices != null ? vertices.Length : 0;

        internal SubMesh[] subMeshes => m_SubMeshes;

        internal int subMeshCount => m_SubMeshes != null ? m_SubMeshes.Length : 0;

        internal int geometryVersion => m_GeometryVersion;

        internal void MarkGeometryDirty()
        {
            m_GeometryVersion++;
        }

        internal ComputeBuffer vertexBuffer
        {
            get
            {
                if (m_VertexBuffer == null && vertices != null && vertices.Length > 0 && SystemInfo.supportsComputeShaders)
                {
                    m_VertexBuffer = new ComputeBuffer(vertices.Length, sizeof(float) * 3);
                    m_VertexBuffer.SetData(vertices);
                }
                return m_VertexBuffer;
            }
        }

        internal ComputeBuffer triangleBuffer
        {
            get
            {
                int[] tris = GetTriangles();
                if (m_TriangleBuffer == null && tris != null && tris.Length > 0 && SystemInfo.supportsComputeShaders)
                {
                    m_TriangleBuffer = new ComputeBuffer(tris.Length, sizeof(int));
                    m_TriangleBuffer.SetData(tris);
                }
                return m_TriangleBuffer;
            }
        }

        internal PolyMesh()
        {
            name = "";
        }

        internal void InitializeWithUnityMesh(Mesh source)
        {
            Clear();
            if (source == null)
                return;

            name = source.name ?? "";
            ApplyAttributesFromUnityMesh(source, MeshChannel.All);
        }

        internal void CopyFrom(PolyMesh other)
        {
            Clear();
            if (other == null)
                return;

            name = other.name ?? "";
            vertices = Util.Duplicate(other.vertices);
            normals = Util.Duplicate(other.normals);
            colors = Util.Duplicate(other.colors);
            tangents = Util.Duplicate(other.tangents);
            uv0 = other.uv0 != null ? new List<Vector4>(other.uv0) : null;
            uv1 = other.uv1 != null ? new List<Vector4>(other.uv1) : null;
            uv2 = other.uv2 != null ? new List<Vector4>(other.uv2) : null;
            uv3 = other.uv3 != null ? new List<Vector4>(other.uv3) : null;
            m_Triangles = Util.Duplicate(other.m_Triangles);

            if (other.m_SubMeshes != null)
            {
                m_SubMeshes = new SubMesh[other.m_SubMeshes.Length];
                for (int i = 0; i < other.m_SubMeshes.Length; i++)
                {
                    var sm = other.m_SubMeshes[i];
                    if (sm != null)
                        m_SubMeshes[i] = new SubMesh(i, sm.topology, sm.indexes);
                }
            }

            if (other.m_BlendShapeFrames != null && other.m_BlendShapeFrames.Count > 0)
            {
                m_BlendShapeFrames = new List<BlendShapeFrame>(other.m_BlendShapeFrames.Count);
                for (int i = 0; i < other.m_BlendShapeFrames.Count; i++)
                {
                    var frame = other.m_BlendShapeFrames[i];
                    m_BlendShapeFrames.Add(new BlendShapeFrame
                    {
                        name = frame.name,
                        weight = frame.weight,
                        deltaVertices = Util.Duplicate(frame.deltaVertices),
                        deltaNormals = Util.Duplicate(frame.deltaNormals),
                        deltaTangents = Util.Duplicate(frame.deltaTangents)
                    });
                }
            }

            m_GeometryVersion++;
        }

        internal List<Vector4> GetUVs(int channel)
        {
            switch (channel)
            {
                case 0: return uv0;
                case 1: return uv1;
                case 2: return uv2;
                case 3: return uv3;
                default: return null;
            }
        }

        internal void SetUVs(int channel, List<Vector4> uvs)
        {
            switch (channel)
            {
                case 0: uv0 = uvs; break;
                case 1: uv1 = uvs; break;
                case 2: uv2 = uvs; break;
                case 3: uv3 = uvs; break;
            }
        }

        internal int[] GetTriangles()
        {
            if (m_Triangles != null && m_Triangles.Length > 0)
                return m_Triangles;

            RefreshFlattenedTriangles();
            return m_Triangles ?? Array.Empty<int>();
        }

        internal void SetSubMeshes(Mesh source)
        {
            if (source == null)
            {
                m_SubMeshes = Array.Empty<SubMesh>();
                m_Triangles = Array.Empty<int>();
                m_GeometryVersion++;
                return;
            }

            int count = source.subMeshCount;
            m_SubMeshes = new SubMesh[count];
            for (int i = 0; i < count; i++)
                m_SubMeshes[i] = new SubMesh(source, i);

            RefreshFlattenedTriangles();
            ReleaseTriangleBuffer();
            m_GeometryVersion++;
        }

        internal void SetSubMeshes(SubMesh[] subMeshes)
        {
            m_SubMeshes = subMeshes ?? Array.Empty<SubMesh>();
            RefreshFlattenedTriangles();
            ReleaseTriangleBuffer();
            m_GeometryVersion++;
        }

        void RefreshFlattenedTriangles()
        {
            if (m_SubMeshes == null || m_SubMeshes.Length == 0)
            {
                if (m_Triangles == null)
                    m_Triangles = Array.Empty<int>();
                return;
            }

            int total = 0;
            for (int s = 0; s < m_SubMeshes.Length; s++)
            {
                var sm = m_SubMeshes[s];
                if (sm != null && sm.topology == MeshTopology.Triangles && sm.indexes != null)
                    total += sm.indexes.Length;
            }

            if (m_Triangles == null || m_Triangles.Length != total)
                m_Triangles = total > 0 ? new int[total] : Array.Empty<int>();

            int offset = 0;
            for (int s = 0; s < m_SubMeshes.Length; s++)
            {
                var sm = m_SubMeshes[s];
                if (sm != null && sm.topology == MeshTopology.Triangles && sm.indexes != null && sm.indexes.Length > 0)
                {
                    Array.Copy(sm.indexes, 0, m_Triangles, offset, sm.indexes.Length);
                    offset += sm.indexes.Length;
                }
            }
        }

        internal void RecalculateNormals()
        {
            if (vertices == null)
                return;

            int vCount = vertices.Length;
            if (vCount == 0)
                return;

            if (normals == null || normals.Length != vCount)
                normals = new Vector3[vCount];
            else
            {
                for (int i = 0; i < vCount; i++)
                    normals[i] = Vector3.zero;
            }

            int[] tris = m_Triangles;
            if (tris == null || tris.Length == 0)
                tris = GetTriangles();

            int triLen = tris.Length - (tris.Length % 3);
            for (int i = 0; i < triLen; i += 3)
            {
                int i0 = tris[i];
                int i1 = tris[i + 1];
                int i2 = tris[i + 2];

                if ((uint)i0 >= (uint)vCount || (uint)i1 >= (uint)vCount || (uint)i2 >= (uint)vCount)
                    continue;

                Vector3 p0 = vertices[i0];
                Vector3 p1 = vertices[i1];
                Vector3 p2 = vertices[i2];

                float e1x = p1.x - p0.x;
                float e1y = p1.y - p0.y;
                float e1z = p1.z - p0.z;

                float e2x = p2.x - p0.x;
                float e2y = p2.y - p0.y;
                float e2z = p2.z - p0.z;

                float nx = e1y * e2z - e1z * e2y;
                float ny = e1z * e2x - e1x * e2z;
                float nz = e1x * e2y - e1y * e2x;

                normals[i0].x += nx;
                normals[i0].y += ny;
                normals[i0].z += nz;

                normals[i1].x += nx;
                normals[i1].y += ny;
                normals[i1].z += nz;

                normals[i2].x += nx;
                normals[i2].y += ny;
                normals[i2].z += nz;
            }

            for (int i = 0; i < vCount; i++)
            {
                Vector3 n = normals[i];
                float sqrMag = n.x * n.x + n.y * n.y + n.z * n.z;
                if (sqrMag > 1e-12f)
                {
                    float inv = 1f / Mathf.Sqrt(sqrMag);
                    normals[i].x = n.x * inv;
                    normals[i].y = n.y * inv;
                    normals[i].z = n.z * inv;
                }
                else
                {
                    normals[i] = Vector3.up;
                }
            }
        }

        internal void ApplyAttributesToUnityMesh(Mesh target, MeshChannel attrib = MeshChannel.All)
        {
            if (target == null)
                return;

            bool all = attrib == MeshChannel.All;

            if (all || (attrib & MeshChannel.Position) != 0)
            {
                if (vertices != null)
                    target.vertices = vertices;
            }

            if (all || (attrib & MeshChannel.Normal) != 0)
            {
                if (normals != null && normals.Length == vertexCount)
                    target.normals = normals;
            }

            if (all || (attrib & MeshChannel.Color) != 0)
            {
                if (colors != null && colors.Length == vertexCount)
                    target.colors = colors;
            }

            if (all || (attrib & MeshChannel.Tangent) != 0)
            {
                if (tangents != null && tangents.Length == vertexCount)
                    target.tangents = tangents;
            }

            if (all || (attrib & MeshChannel.UV0) != 0)
            {
                if (uv0 != null && uv0.Count == vertexCount)
                    target.SetUVs(0, uv0);
            }

            if (all || (attrib & MeshChannel.UV2) != 0)
            {
                if (uv1 != null && uv1.Count == vertexCount)
                    target.SetUVs(1, uv1);
            }

            if (all || (attrib & MeshChannel.UV3) != 0)
            {
                if (uv2 != null && uv2.Count == vertexCount)
                    target.SetUVs(2, uv2);
            }

            if (all || (attrib & MeshChannel.UV4) != 0)
            {
                if (uv3 != null && uv3.Count == vertexCount)
                    target.SetUVs(3, uv3);
            }

            if (all)
            {
                if (m_SubMeshes != null && m_SubMeshes.Length > 0)
                {
                    target.subMeshCount = m_SubMeshes.Length;
                    for (int i = 0; i < m_SubMeshes.Length; i++)
                    {
                        var sm = m_SubMeshes[i];
                        if (sm != null && sm.indexes != null)
                            target.SetIndices(sm.indexes, sm.topology, i);
                    }
                    RefreshFlattenedTriangles();
                }
                else if (m_Triangles != null && m_Triangles.Length > 0)
                {
                    target.triangles = m_Triangles;
                }

                if (m_BlendShapeFrames != null && m_BlendShapeFrames.Count > 0)
                {
                    target.ClearBlendShapes();
                    for (int i = 0; i < m_BlendShapeFrames.Count; i++)
                    {
                        var frame = m_BlendShapeFrames[i];
                        target.AddBlendShapeFrame(frame.name, frame.weight, frame.deltaVertices, frame.deltaNormals, frame.deltaTangents);
                    }
                }

                target.RecalculateBounds();
            }
        }

        internal void ApplyAttributesFromUnityMesh(Mesh source, MeshChannel attrib = MeshChannel.All)
        {
            if (source == null)
                return;

            bool all = attrib == MeshChannel.All;

            if (all || (attrib & MeshChannel.Position) != 0)
            {
                vertices = source.vertices;
                ReleaseVertexBuffer();
                m_GeometryVersion++;
            }

            if (all || (attrib & MeshChannel.Normal) != 0)
            {
                normals = source.normals;
            }

            if (all || (attrib & MeshChannel.Color) != 0)
            {
                colors = source.colors;
            }

            if (all || (attrib & MeshChannel.Tangent) != 0)
            {
                tangents = source.tangents;
            }

            if (all || (attrib & MeshChannel.UV0) != 0)
            {
                if (uv0 == null) uv0 = new List<Vector4>();
                else uv0.Clear();
                source.GetUVs(0, uv0);
            }

            if (all || (attrib & MeshChannel.UV2) != 0)
            {
                if (uv1 == null) uv1 = new List<Vector4>();
                else uv1.Clear();
                source.GetUVs(1, uv1);
            }

            if (all || (attrib & MeshChannel.UV3) != 0)
            {
                if (uv2 == null) uv2 = new List<Vector4>();
                else uv2.Clear();
                source.GetUVs(2, uv2);
            }

            if (all || (attrib & MeshChannel.UV4) != 0)
            {
                if (uv3 == null) uv3 = new List<Vector4>();
                else uv3.Clear();
                source.GetUVs(3, uv3);
            }

            if (all)
            {
                SetSubMeshes(source);

                int blendCount = source.blendShapeCount;
                if (blendCount > 0)
                {
                    if (m_BlendShapeFrames == null)
                        m_BlendShapeFrames = new List<BlendShapeFrame>();
                    else
                        m_BlendShapeFrames.Clear();

                    int vCount = source.vertexCount;
                    for (int s = 0; s < blendCount; s++)
                    {
                        string shapeName = source.GetBlendShapeName(s);
                        int frameCount = source.GetBlendShapeFrameCount(s);
                        for (int f = 0; f < frameCount; f++)
                        {
                            var dv = new Vector3[vCount];
                            var dn = new Vector3[vCount];
                            var dt = new Vector3[vCount];
                            source.GetBlendShapeFrameVertices(s, f, dv, dn, dt);
                            m_BlendShapeFrames.Add(new BlendShapeFrame
                            {
                                name = shapeName,
                                weight = source.GetBlendShapeFrameWeight(s, f),
                                deltaVertices = dv,
                                deltaNormals = dn,
                                deltaTangents = dt
                            });
                        }
                    }
                }
                else if (m_BlendShapeFrames != null)
                {
                    m_BlendShapeFrames.Clear();
                }
            }
        }

        internal Mesh ToUnityMesh()
        {
            UpdateMeshFromData();
            return m_Mesh;
        }

        internal void UpdateMeshFromData()
        {
            if (m_Mesh == null)
            {
                m_Mesh = new Mesh { name = name ?? "" };
                ownsMesh = true;
            }
            else
            {
                m_Mesh.name = name ?? "";
            }

            ApplyAttributesToUnityMesh(m_Mesh, MeshChannel.All);
        }

        internal void RefreshComputeBuffers()
        {
            if (m_VertexBuffer != null && vertices != null && vertices.Length == m_VertexBuffer.count)
                m_VertexBuffer.SetData(vertices);
            else
                ReleaseVertexBuffer();
        }

        internal bool IsValid()
        {
            if (vertices == null || vertices.Length == 0)
                return false;
            int[] tris = GetTriangles();
            return tris != null && tris.Length > 0;
        }

        internal void Clear()
        {
            ClearBuffers();
            PolyMeshUtility.ClearCache(this);
            vertices = null;
            normals = null;
            colors = null;
            tangents = null;
            uv0 = null;
            uv1 = null;
            uv2 = null;
            uv3 = null;
            m_Triangles = null;
            m_SubMeshes = null;
            m_BlendShapeFrames?.Clear();
            m_GeometryVersion++;
        }

        internal void ClearBuffers()
        {
            ReleaseVertexBuffer();
            ReleaseTriangleBuffer();
        }

        void ReleaseVertexBuffer()
        {
            if (m_VertexBuffer != null)
            {
                m_VertexBuffer.Release();
                m_VertexBuffer = null;
            }
        }

        void ReleaseTriangleBuffer()
        {
            if (m_TriangleBuffer != null)
            {
                m_TriangleBuffer.Release();
                m_TriangleBuffer = null;
            }
        }
    }
}
