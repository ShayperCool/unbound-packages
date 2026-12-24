// Clean-room Unbound TMP_MeshInfo (MIT License)
using System;
using UnityEngine;

namespace TMPro
{
    public partial struct TMP_MeshInfo
    {
        private static readonly Color32 s_DefaultColor = new Color32(255, 255, 255, 255);
        private static readonly Vector3 s_DefaultNormal = new Vector3(0f, 0f, -1f);
        private static readonly Vector4 s_DefaultTangent = new Vector4(-1f, 0f, 0f, 1f);

        public Mesh mesh;
        public int vertexCount;
        public Vector3[] vertices;
        public Vector3[] normals;
        public Vector4[] tangents;
        public Vector4[] uvs0;
        public Vector2[] uvs2;
        public Color32[] colors32;
        public int[] triangles;
        public Material material;

        public TMP_MeshInfo(Mesh mesh, int size)
        {
            this.mesh = mesh;
            this.material = null;
            vertexCount = 0;
            size = Mathf.Min(size, 16383);
            int vSize = size * 4;
            int tSize = size * 6;
            vertices = new Vector3[vSize];
            uvs0 = new Vector4[vSize];
            uvs2 = new Vector2[vSize];
            colors32 = new Color32[vSize];
            normals = new Vector3[vSize];
            tangents = new Vector4[vSize];
            triangles = new int[tSize];
            InitQuadDefaults(0, size);
            UploadAllToMesh();
        }

        public TMP_MeshInfo(Mesh mesh, int size, bool isVolumetric) : this(mesh, size) { }

        private void InitQuadDefaults(int startQuad, int quadCount)
        {
            for (int i = startQuad; i < quadCount; i++)
            {
                int v = i * 4;
                int t = i * 6;
                normals[v] = normals[v + 1] = normals[v + 2] = normals[v + 3] = s_DefaultNormal;
                tangents[v] = tangents[v + 1] = tangents[v + 2] = tangents[v + 3] = s_DefaultTangent;
                colors32[v] = colors32[v + 1] = colors32[v + 2] = colors32[v + 3] = s_DefaultColor;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v + 2;
                triangles[t + 4] = v + 3;
                triangles[t + 5] = v;
            }
        }

        internal void UploadAllToMesh()
        {
            if (mesh == null) return;
            mesh.Clear();
            if (vertices == null || vertices.Length == 0) return;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.SetUVs(0, uvs0);
            mesh.uv2 = uvs2;
            mesh.colors32 = colors32;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
        }

        public void ResizeMeshInfo(int size)
        {
            ResizeMeshInfo(size, false);
        }

        public void ResizeMeshInfo(int size, bool isVolumetric)
        {
            size = Mathf.Min(Mathf.Max(size, 1), 16383);
            int oldQuads = vertices != null ? vertices.Length / 4 : 0;
            int vSize = size * 4;
            int tSize = size * 6;
            Array.Resize(ref vertices, vSize);
            Array.Resize(ref normals, vSize);
            Array.Resize(ref tangents, vSize);
            Array.Resize(ref uvs0, vSize);
            Array.Resize(ref uvs2, vSize);
            Array.Resize(ref colors32, vSize);
            Array.Resize(ref triangles, tSize);
            if (size > oldQuads)
                InitQuadDefaults(oldQuads, size);
            UploadAllToMesh();
        }

        public void Clear()
        {
            if (vertices == null) return;
            Array.Clear(vertices, 0, vertices.Length);
            vertexCount = 0;
            if (mesh != null)
                mesh.vertices = vertices;
        }

        public void Clear(bool uploadChanges)
        {
            if (vertices == null) return;
            Array.Clear(vertices, 0, vertices.Length);
            vertexCount = 0;
            if (uploadChanges && mesh != null)
                mesh.vertices = vertices;
        }

        public void ClearUnusedVertices()
        {
            if (vertices == null) return;
            int len = vertices.Length - vertexCount;
            if (len > 0)
                Array.Clear(vertices, vertexCount, len);
        }

        public void ClearUnusedVertices(int startIndex)
        {
            if (vertices == null) return;
            int len = vertices.Length - startIndex;
            if (len > 0)
                Array.Clear(vertices, startIndex, len);
        }

        public void ClearUnusedVertices(int startIndex, bool updateMesh)
        {
            ClearUnusedVertices(startIndex);
            if (updateMesh && mesh != null)
                mesh.vertices = vertices;
        }

        public void SortGeometry(VertexSortingOrder order)
        {
            if (order == VertexSortingOrder.Reverse && vertexCount > 4)
            {
                int quads = vertexCount / 4;
                for (int i = 0; i < quads / 2; i++)
                    SwapVertexData(i * 4, (quads - 1 - i) * 4);
            }
        }

        public void SortGeometry(System.Collections.Generic.IList<int> sortingOrder)
        {
            if (sortingOrder == null || vertices == null) return;
            int count = sortingOrder.Count;
            if (count * 4 > vertices.Length) return;
            for (int i = 0; i < count; i++)
            {
                int dst = sortingOrder[i];
                while (dst < i) dst = sortingOrder[dst];
                if (dst != i) SwapVertexData(i * 4, dst * 4);
            }
        }

        public void SwapVertexData(int src, int dst)
        {
            for (int k = 0; k < 4; k++)
            {
                int s = src + k;
                int d = dst + k;
                var vp = vertices[d]; vertices[d] = vertices[s]; vertices[s] = vp;
                var u0 = uvs0[d]; uvs0[d] = uvs0[s]; uvs0[s] = u0;
                var u2 = uvs2[d]; uvs2[d] = uvs2[s]; uvs2[s] = u2;
                var c = colors32[d]; colors32[d] = colors32[s]; colors32[s] = c;
            }
        }
    }
}
