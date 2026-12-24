// Clean-room Unbound UGUI VertexHelper (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.UI
{
    public partial class VertexHelper : IDisposable
    {
        private List<Vector3> m_Positions;
        private List<Color32> m_Colors;
        private List<Vector4> m_Uv0S;
        private List<Vector4> m_Uv1S;
        private List<Vector4> m_Uv2S;
        private List<Vector4> m_Uv3S;
        private List<Vector3> m_Normals;
        private List<Vector4> m_Tangents;
        // Reflection-visible private field preserved for third-party UI package compatibility
        private List<int> m_Indices;

        private static readonly Vector4 s_DefaultTangent = new Vector4(1.0f, 0.0f, 0.0f, -1.0f);
        private static readonly Vector3 s_DefaultNormal = Vector3.back;
        private bool m_ListsInitalized;

        public VertexHelper() { }

        public VertexHelper(Mesh m)
        {
            InitializeListIfRequired();
            if (m == null) return;
            m_Positions.AddRange(m.vertices);
            m_Colors.AddRange(m.colors32);
            var uv0 = UguiListPool<Vector4>.Get();
            var uv1 = UguiListPool<Vector4>.Get();
            var uv2 = UguiListPool<Vector4>.Get();
            var uv3 = UguiListPool<Vector4>.Get();
            m.GetUVs(0, uv0);
            m.GetUVs(1, uv1);
            m.GetUVs(2, uv2);
            m.GetUVs(3, uv3);
            int count = m_Positions.Count;
            FillOrPad(m_Uv0S, uv0, count);
            FillOrPad(m_Uv1S, uv1, count);
            FillOrPad(m_Uv2S, uv2, count);
            FillOrPad(m_Uv3S, uv3, count);
            UguiListPool<Vector4>.Release(uv0);
            UguiListPool<Vector4>.Release(uv1);
            UguiListPool<Vector4>.Release(uv2);
            UguiListPool<Vector4>.Release(uv3);
            m_Normals.AddRange(m.normals);
            while (m_Normals.Count < count) m_Normals.Add(s_DefaultNormal);
            m_Tangents.AddRange(m.tangents);
            while (m_Tangents.Count < count) m_Tangents.Add(s_DefaultTangent);
            while (m_Colors.Count < count) m_Colors.Add(new Color32(255, 255, 255, 255));
            m_Indices.AddRange(m.GetIndices(0));
        }

        private static void FillOrPad(List<Vector4> dst, List<Vector4> src, int count)
        {
            dst.AddRange(src);
            while (dst.Count < count) dst.Add(Vector4.zero);
        }

        private void InitializeListIfRequired()
        {
            if (m_ListsInitalized) return;
            m_Positions = UguiListPool<Vector3>.Get();
            m_Colors = UguiListPool<Color32>.Get();
            m_Uv0S = UguiListPool<Vector4>.Get();
            m_Uv1S = UguiListPool<Vector4>.Get();
            m_Uv2S = UguiListPool<Vector4>.Get();
            m_Uv3S = UguiListPool<Vector4>.Get();
            m_Normals = UguiListPool<Vector3>.Get();
            m_Tangents = UguiListPool<Vector4>.Get();
            m_Indices = UguiListPool<int>.Get();
            m_ListsInitalized = true;
        }

        public void Dispose()
        {
            if (!m_ListsInitalized) return;
            UguiListPool<Vector3>.Release(m_Positions);
            UguiListPool<Color32>.Release(m_Colors);
            UguiListPool<Vector4>.Release(m_Uv0S);
            UguiListPool<Vector4>.Release(m_Uv1S);
            UguiListPool<Vector4>.Release(m_Uv2S);
            UguiListPool<Vector4>.Release(m_Uv3S);
            UguiListPool<Vector3>.Release(m_Normals);
            UguiListPool<Vector4>.Release(m_Tangents);
            UguiListPool<int>.Release(m_Indices);
            m_Positions = null;
            m_Colors = null;
            m_Uv0S = null;
            m_Uv1S = null;
            m_Uv2S = null;
            m_Uv3S = null;
            m_Normals = null;
            m_Tangents = null;
            m_Indices = null;
            m_ListsInitalized = false;
        }

        public void Clear()
        {
            if (!m_ListsInitalized) return;
            m_Positions.Clear();
            m_Colors.Clear();
            m_Uv0S.Clear();
            m_Uv1S.Clear();
            m_Uv2S.Clear();
            m_Uv3S.Clear();
            m_Normals.Clear();
            m_Tangents.Clear();
            m_Indices.Clear();
        }

        public int currentVertCount => m_Positions != null ? m_Positions.Count : 0;
        public int currentIndexCount => m_Indices != null ? m_Indices.Count : 0;

        public void PopulateUIVertex(ref UIVertex vertex, int i)
        {
            InitializeListIfRequired();
            vertex.position = m_Positions[i];
            vertex.color = m_Colors[i];
            vertex.uv0 = m_Uv0S[i];
            vertex.uv1 = m_Uv1S[i];
            vertex.uv2 = m_Uv2S[i];
            vertex.uv3 = m_Uv3S[i];
            vertex.normal = m_Normals[i];
            vertex.tangent = m_Tangents[i];
        }

        public void SetUIVertex(UIVertex vertex, int i)
        {
            InitializeListIfRequired();
            m_Positions[i] = vertex.position;
            m_Colors[i] = vertex.color;
            m_Uv0S[i] = vertex.uv0;
            m_Uv1S[i] = vertex.uv1;
            m_Uv2S[i] = vertex.uv2;
            m_Uv3S[i] = vertex.uv3;
            m_Normals[i] = vertex.normal;
            m_Tangents[i] = vertex.tangent;
        }

        public void FillMesh(Mesh mesh)
        {
            mesh.Clear();
            if (!m_ListsInitalized || m_Positions.Count == 0)
                return;
            if (m_Positions.Count >= 65000)
                throw new ArgumentException("Mesh can not have more than 65000 vertices");

            mesh.SetVertices(m_Positions);
            mesh.SetColors(m_Colors);
            mesh.SetUVs(0, m_Uv0S);
            mesh.SetUVs(1, m_Uv1S);
            mesh.SetUVs(2, m_Uv2S);
            mesh.SetUVs(3, m_Uv3S);
            mesh.SetNormals(m_Normals);
            mesh.SetTangents(m_Tangents);
            mesh.SetTriangles(m_Indices, 0);
            mesh.RecalculateBounds();
        }

        public void AddVert(Vector3 position, Color32 color, Vector4 uv0, Vector4 uv1, Vector4 uv2, Vector4 uv3, Vector3 normal, Vector4 tangent)
        {
            InitializeListIfRequired();
            m_Positions.Add(position);
            m_Colors.Add(color);
            m_Uv0S.Add(uv0);
            m_Uv1S.Add(uv1);
            m_Uv2S.Add(uv2);
            m_Uv3S.Add(uv3);
            m_Normals.Add(normal);
            m_Tangents.Add(tangent);
        }

        public void AddVert(Vector3 position, Color32 color, Vector4 uv0, Vector4 uv1, Vector3 normal, Vector4 tangent)
        {
            AddVert(position, color, uv0, uv1, Vector4.zero, Vector4.zero, normal, tangent);
        }

        public void AddVert(Vector3 position, Color32 color, Vector4 uv0)
        {
            AddVert(position, color, uv0, Vector4.zero, Vector4.zero, Vector4.zero, s_DefaultNormal, s_DefaultTangent);
        }

        public void AddVert(UIVertex v)
        {
            AddVert(v.position, v.color, v.uv0, v.uv1, v.uv2, v.uv3, v.normal, v.tangent);
        }

        public void AddTriangle(int idx0, int idx1, int idx2)
        {
            InitializeListIfRequired();
            m_Indices.Add(idx0);
            m_Indices.Add(idx1);
            m_Indices.Add(idx2);
        }

        public void AddUIVertexQuad(UIVertex[] verts)
        {
            int startIndex = currentVertCount;
            for (int i = 0; i < 4; i++)
                AddVert(verts[i].position, verts[i].color, verts[i].uv0, verts[i].uv1, verts[i].uv2, verts[i].uv3, verts[i].normal, verts[i].tangent);
            AddTriangle(startIndex, startIndex + 1, startIndex + 2);
            AddTriangle(startIndex + 2, startIndex + 3, startIndex);
        }

        public void AddUIVertexStream(List<UIVertex> verts, List<int> indices)
        {
            InitializeListIfRequired();
            if (verts != null)
            {
                for (int i = 0; i < verts.Count; i++)
                    AddVert(verts[i]);
            }
            if (indices != null)
            {
                for (int i = 0; i < indices.Count; i++)
                    m_Indices.Add(indices[i]);
            }
        }

        public void AddUIVertexTriangleStream(List<UIVertex> verts)
        {
            if (verts == null) return;
            InitializeListIfRequired();
            int count = verts.Count;
            for (int i = 0; i < count; i++)
            {
                AddVert(verts[i]);
                m_Indices.Add(m_Positions.Count - 1);
            }
        }

        public void GetUIVertexStream(List<UIVertex> stream)
        {
            if (stream == null) return;
            InitializeListIfRequired();
            int count = m_Indices.Count;
            for (int i = 0; i < count; i++)
            {
                var v = new UIVertex();
                PopulateUIVertex(ref v, m_Indices[i]);
                stream.Add(v);
            }
        }
    }
}
