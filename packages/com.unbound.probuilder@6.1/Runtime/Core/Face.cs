using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEngine.ProBuilder
{
    [Serializable]
    public sealed class Face
    {
        [SerializeField, FormerlySerializedAs("_indices")]
        private int[] m_Indexes;

        [SerializeField, FormerlySerializedAs("_smoothingGroup")]
        private int m_SmoothingGroup;

        [SerializeField, FormerlySerializedAs("_uv")]
        private AutoUnwrapSettings m_Uv;

        [SerializeField, FormerlySerializedAs("_mat")]
        private Material m_Material;

        [SerializeField]
        private int m_SubmeshIndex;

        [SerializeField, FormerlySerializedAs("manualUV")]
        private bool m_ManualUV;

        [SerializeField]
        internal int elementGroup;

        [SerializeField]
        private int m_TextureGroup;

        [NonSerialized] private int[] m_DistinctIndexes;
        [NonSerialized] private Edge[] m_Edges;
        [NonSerialized] private ReadOnlyCollection<int> m_IndexesView;
        [NonSerialized] private ReadOnlyCollection<int> m_DistinctIndexesView;
        [NonSerialized] private ReadOnlyCollection<Edge> m_EdgesView;

        internal int[] indexesInternal
        {
            get => m_Indexes;
            set
            {
                m_Indexes = value ?? Array.Empty<int>();
                InvalidateCache();
            }
        }

        public ReadOnlyCollection<int> indexes
        {
            get
            {
                if (m_IndexesView == null)
                    m_IndexesView = new ReadOnlyCollection<int>(m_Indexes ?? Array.Empty<int>());
                return m_IndexesView;
            }
        }

        internal int[] distinctIndexesInternal
        {
            get
            {
                if (m_DistinctIndexes == null)
                    CacheDistinctIndexes();
                return m_DistinctIndexes;
            }
        }

        public ReadOnlyCollection<int> distinctIndexes
        {
            get
            {
                if (m_DistinctIndexesView == null)
                    m_DistinctIndexesView = new ReadOnlyCollection<int>(distinctIndexesInternal);
                return m_DistinctIndexesView;
            }
        }

        internal Edge[] edgesInternal
        {
            get
            {
                if (m_Edges == null)
                    CacheEdges();
                return m_Edges;
            }
        }

        public ReadOnlyCollection<Edge> edges
        {
            get
            {
                if (m_EdgesView == null)
                    m_EdgesView = new ReadOnlyCollection<Edge>(edgesInternal);
                return m_EdgesView;
            }
        }

        public bool manualUV { get => m_ManualUV; set => m_ManualUV = value; }
        public int textureGroup { get => m_TextureGroup; set => m_TextureGroup = value; }
        public int smoothingGroup { get => m_SmoothingGroup; set => m_SmoothingGroup = value; }

        [Obsolete("Face.material is deprecated. Please use submeshIndex instead.")]
        public Material material { get => m_Material; set => m_Material = value; }

        public int submeshIndex { get => m_SubmeshIndex; set => m_SubmeshIndex = value; }
        public AutoUnwrapSettings uv { get => m_Uv; set => m_Uv = value; }

        public int this[int i] => m_Indexes[i];

        public Face()
        {
            m_Indexes = Array.Empty<int>();
            m_SubmeshIndex = 0;
            m_SmoothingGroup = 0;
            m_TextureGroup = -1;
            m_Uv = AutoUnwrapSettings.tile;
        }

        public Face(IEnumerable<int> indices)
        {
            m_SubmeshIndex = 0;
            m_SmoothingGroup = 0;
            m_TextureGroup = -1;
            m_Uv = AutoUnwrapSettings.tile;
            SetIndexes(indices);
        }

        public Face(Face other)
        {
            m_Indexes = Array.Empty<int>();
            CopyFrom(other);
        }

        public void CopyFrom(Face other)
        {
            if (other == null)
                throw new ArgumentNullException(nameof(other));
            int len = other.m_Indexes != null ? other.m_Indexes.Length : 0;
            m_Indexes = new int[len];
            if (len > 0)
                Array.Copy(other.m_Indexes, m_Indexes, len);
            m_SmoothingGroup = other.m_SmoothingGroup;
            m_Uv = new AutoUnwrapSettings(other.m_Uv);
            m_Material = other.m_Material;
            m_SubmeshIndex = other.m_SubmeshIndex;
            m_ManualUV = other.m_ManualUV;
            m_TextureGroup = other.m_TextureGroup;
            elementGroup = other.elementGroup;
            InvalidateCache();
        }

        public void SetIndexes(IEnumerable<int> indices)
        {
            if (indices == null)
                throw new ArgumentNullException(nameof(indices));

            if (indices is int[] arr)
            {
                if (arr.Length % 3 != 0)
                    throw new ArgumentException("Face indexes must be a multiple of 3.");
                m_Indexes = new int[arr.Length];
                Array.Copy(arr, m_Indexes, arr.Length);
            }
            else if (indices is IList<int> list)
            {
                if (list.Count % 3 != 0)
                    throw new ArgumentException("Face indexes must be a multiple of 3.");
                m_Indexes = new int[list.Count];
                for (int i = 0; i < list.Count; i++)
                    m_Indexes[i] = list[i];
            }
            else
            {
                var tmp = new List<int>(indices);
                if (tmp.Count % 3 != 0)
                    throw new ArgumentException("Face indexes must be a multiple of 3.");
                m_Indexes = tmp.ToArray();
            }
            InvalidateCache();
        }

        internal void InvalidateCache()
        {
            m_DistinctIndexes = null;
            m_Edges = null;
            m_IndexesView = null;
            m_DistinctIndexesView = null;
            m_EdgesView = null;
        }

        private void CacheDistinctIndexes()
        {
            if (m_Indexes == null || m_Indexes.Length == 0)
            {
                m_DistinctIndexes = Array.Empty<int>();
                return;
            }
            int len = m_Indexes.Length;
            // Fast path for triangles and quads without HashSet allocation
            if (len <= 12)
            {
                var buf = new int[len];
                int count = 0;
                for (int i = 0; i < len; i++)
                {
                    int v = m_Indexes[i];
                    bool dup = false;
                    for (int j = 0; j < count; j++)
                    {
                        if (buf[j] == v) { dup = true; break; }
                    }
                    if (!dup) buf[count++] = v;
                }
                if (count == len)
                {
                    m_DistinctIndexes = buf;
                }
                else
                {
                    m_DistinctIndexes = new int[count];
                    Array.Copy(buf, m_DistinctIndexes, count);
                }
                return;
            }

            var seen = new HashSet<int>();
            var list = new List<int>(len / 2);
            for (int i = 0; i < len; i++)
            {
                int v = m_Indexes[i];
                if (seen.Add(v))
                    list.Add(v);
            }
            m_DistinctIndexes = list.ToArray();
        }

        private void CacheEdges()
        {
            if (m_Indexes == null || m_Indexes.Length < 3)
            {
                m_Edges = Array.Empty<Edge>();
                return;
            }

            int triCount = m_Indexes.Length / 3;
            // Perimeter edges appear exactly once across the face's triangles (internal diagonals appear twice)
            if (triCount == 1)
            {
                int a = m_Indexes[0], b = m_Indexes[1], c = m_Indexes[2];
                m_Edges = new[] { new Edge(a, b), new Edge(b, c), new Edge(c, a) };
                return;
            }

            if (triCount == 2)
            {
                var all = new Edge[6];
                all[0] = new Edge(m_Indexes[0], m_Indexes[1]);
                all[1] = new Edge(m_Indexes[1], m_Indexes[2]);
                all[2] = new Edge(m_Indexes[2], m_Indexes[0]);
                all[3] = new Edge(m_Indexes[3], m_Indexes[4]);
                all[4] = new Edge(m_Indexes[4], m_Indexes[5]);
                all[5] = new Edge(m_Indexes[5], m_Indexes[3]);

                var perim = new Edge[6];
                int pCount = 0;
                for (int i = 0; i < 6; i++)
                {
                    bool shared = false;
                    for (int j = 0; j < 6; j++)
                    {
                        if (i != j && all[i].Equals(all[j]))
                        {
                            shared = true;
                            break;
                        }
                    }
                    if (!shared)
                        perim[pCount++] = all[i];
                }
                m_Edges = new Edge[pCount];
                Array.Copy(perim, m_Edges, pCount);
                return;
            }

            var edgeCounts = new Dictionary<Edge, int>(triCount * 3);
            var ordered = new List<Edge>(triCount * 3);
            for (int i = 0; i + 2 < m_Indexes.Length; i += 3)
            {
                AddEdgeCount(new Edge(m_Indexes[i], m_Indexes[i + 1]), edgeCounts, ordered);
                AddEdgeCount(new Edge(m_Indexes[i + 1], m_Indexes[i + 2]), edgeCounts, ordered);
                AddEdgeCount(new Edge(m_Indexes[i + 2], m_Indexes[i]), edgeCounts, ordered);
            }

            var result = new List<Edge>(ordered.Count);
            for (int i = 0; i < ordered.Count; i++)
            {
                if (edgeCounts[ordered[i]] == 1)
                    result.Add(ordered[i]);
            }
            m_Edges = result.ToArray();
        }

        private static void AddEdgeCount(Edge e, Dictionary<Edge, int> counts, List<Edge> ordered)
        {
            if (counts.TryGetValue(e, out int c))
                counts[e] = c + 1;
            else
            {
                counts[e] = 1;
                ordered.Add(e);
            }
        }

        public bool Contains(int a, int b, int c)
        {
            if (m_Indexes == null) return false;
            for (int i = 0; i + 2 < m_Indexes.Length; i += 3)
            {
                int i0 = m_Indexes[i], i1 = m_Indexes[i + 1], i2 = m_Indexes[i + 2];
                if ((a == i0 || a == i1 || a == i2) &&
                    (b == i0 || b == i1 || b == i2) &&
                    (c == i0 || c == i1 || c == i2))
                    return true;
            }
            return false;
        }

        public bool IsQuad()
        {
            return m_Indexes != null && m_Indexes.Length == 6 && distinctIndexesInternal.Length == 4;
        }

        public int[] ToQuad()
        {
            if (!IsQuad())
                throw new InvalidOperationException("Face is not representable as a quad.");

            // Find the shared diagonal between tri0 (0,1,2) and tri1 (3,4,5)
            int[] shared = new int[2];
            int sc = 0;
            for (int i = 0; i < 3; i++)
            {
                int v = m_Indexes[i];
                if (v == m_Indexes[3] || v == m_Indexes[4] || v == m_Indexes[5])
                {
                    if (sc < 2) shared[sc++] = v;
                }
            }
            if (sc != 2)
                return distinctIndexesInternal;

            // Find unique vertex in tri0 and unique vertex in tri1, preserve tri0 winding
            int u0 = -1, u0Pos = -1;
            for (int i = 0; i < 3; i++)
            {
                if (m_Indexes[i] != shared[0] && m_Indexes[i] != shared[1])
                {
                    u0 = m_Indexes[i];
                    u0Pos = i;
                    break;
                }
            }
            int u1 = -1;
            for (int i = 3; i < 6; i++)
            {
                if (m_Indexes[i] != shared[0] && m_Indexes[i] != shared[1])
                {
                    u1 = m_Indexes[i];
                    break;
                }
            }
            int nextAfterU0 = m_Indexes[(u0Pos + 1) % 3];
            int prevBeforeU0 = m_Indexes[(u0Pos + 2) % 3];
            return new[] { u0, nextAfterU0, u1, prevBeforeU0 };
        }

        public void Reverse()
        {
            if (m_Indexes == null) return;
            for (int i = 0; i + 2 < m_Indexes.Length; i += 3)
            {
                int tmp = m_Indexes[i + 1];
                m_Indexes[i + 1] = m_Indexes[i + 2];
                m_Indexes[i + 2] = tmp;
            }
            InvalidateCache();
        }

        public void ShiftIndexes(int offset)
        {
            if (m_Indexes == null) return;
            for (int i = 0; i < m_Indexes.Length; i++)
                m_Indexes[i] += offset;
            InvalidateCache();
        }

        public void ShiftIndexesToZero()
        {
            if (m_Indexes == null || m_Indexes.Length == 0) return;
            int min = m_Indexes[0];
            for (int i = 1; i < m_Indexes.Length; i++)
                if (m_Indexes[i] < min) min = m_Indexes[i];
            if (min != 0)
                ShiftIndexes(-min);
        }

        public override string ToString()
        {
            if (m_Indexes == null) return "Face()";
            return $"Face({m_Indexes.Length / 3} tris, submesh={m_SubmeshIndex}, smooth={m_SmoothingGroup})";
        }
    }
}
