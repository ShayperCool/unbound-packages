using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEngine.ProBuilder
{
    [Serializable]
    public sealed class SharedVertex : ICollection<int>
    {
        [SerializeField, FormerlySerializedAs("array"), FormerlySerializedAs("m_Vertexes")]
        private int[] m_Vertices;

        internal int[] arrayInternal => m_Vertices;

        public int Count => m_Vertices != null ? m_Vertices.Length : 0;
        public bool IsReadOnly => false;

        public int this[int i]
        {
            get => m_Vertices[i];
            set => m_Vertices[i] = value;
        }

        public SharedVertex(IEnumerable<int> indexes)
        {
            if (indexes == null)
                throw new ArgumentNullException(nameof(indexes));
            if (indexes is int[] arr)
            {
                m_Vertices = new int[arr.Length];
                Array.Copy(arr, m_Vertices, arr.Length);
            }
            else if (indexes is IList<int> list)
            {
                m_Vertices = new int[list.Count];
                for (int i = 0; i < list.Count; i++)
                    m_Vertices[i] = list[i];
            }
            else
            {
                var tmp = new List<int>(indexes);
                m_Vertices = tmp.ToArray();
            }
        }

        public SharedVertex(SharedVertex sharedVertex)
        {
            if (sharedVertex == null)
                throw new ArgumentNullException(nameof(sharedVertex));
            int len = sharedVertex.m_Vertices != null ? sharedVertex.m_Vertices.Length : 0;
            m_Vertices = new int[len];
            if (len > 0)
                Array.Copy(sharedVertex.m_Vertices, m_Vertices, len);
        }

        internal SharedVertex(int[] rawOwnedArray, bool takeOwnership)
        {
            m_Vertices = takeOwnership ? rawOwnedArray : (int[])rawOwnedArray.Clone();
        }

        public void Add(int item)
        {
            if (m_Vertices == null)
            {
                m_Vertices = new[] { item };
                return;
            }
            for (int i = 0; i < m_Vertices.Length; i++)
                if (m_Vertices[i] == item) return;
            var next = new int[m_Vertices.Length + 1];
            Array.Copy(m_Vertices, next, m_Vertices.Length);
            next[m_Vertices.Length] = item;
            m_Vertices = next;
        }

        public void Clear()
        {
            m_Vertices = Array.Empty<int>();
        }

        public bool Contains(int item)
        {
            if (m_Vertices == null) return false;
            for (int i = 0; i < m_Vertices.Length; i++)
                if (m_Vertices[i] == item) return true;
            return false;
        }

        public void CopyTo(int[] array, int arrayIndex)
        {
            if (m_Vertices != null)
                m_Vertices.CopyTo(array, arrayIndex);
        }

        public bool Remove(int item)
        {
            if (m_Vertices == null) return false;
            int idx = Array.IndexOf(m_Vertices, item);
            if (idx < 0) return false;
            var next = new int[m_Vertices.Length - 1];
            if (idx > 0) Array.Copy(m_Vertices, 0, next, 0, idx);
            if (idx < m_Vertices.Length - 1) Array.Copy(m_Vertices, idx + 1, next, idx, m_Vertices.Length - idx - 1);
            m_Vertices = next;
            return true;
        }

        public IEnumerator<int> GetEnumerator()
        {
            return ((IEnumerable<int>)(m_Vertices ?? Array.Empty<int>())).GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public override string ToString()
        {
            return m_Vertices == null ? "" : string.Join(", ", m_Vertices);
        }

        public static void GetSharedVertexLookup(IList<SharedVertex> sharedVertices, Dictionary<int, int> lookup)
        {
            if (lookup == null)
                throw new ArgumentNullException(nameof(lookup));
            lookup.Clear();
            if (sharedVertices == null) return;
            int count = sharedVertices.Count;
            for (int i = 0; i < count; i++)
            {
                var sv = sharedVertices[i];
                if (sv == null || sv.m_Vertices == null) continue;
                var arr = sv.m_Vertices;
                for (int j = 0; j < arr.Length; j++)
                    lookup[arr[j]] = i;
            }
        }

        private readonly struct QuantizedPosKey : IEquatable<QuantizedPosKey>
        {
            public readonly long x, y, z;
            public readonly byte largeMask;

            public QuantizedPosKey(Vector3 v)
            {
                const double invEps = 10000.0; // 0.0001 precision
                const double largeThreshold = 1e10; // at |c| >= 1e10, float ULP >= 1024 >> 0.0001
                byte mask = 0;

                if (System.Math.Abs(v.x) < largeThreshold)
                    x = (long)System.Math.Round(v.x * invEps);
                else
                {
                    mask |= 1;
                    x = BitConverter.SingleToInt32Bits(v.x);
                }

                if (System.Math.Abs(v.y) < largeThreshold)
                    y = (long)System.Math.Round(v.y * invEps);
                else
                {
                    mask |= 2;
                    y = BitConverter.SingleToInt32Bits(v.y);
                }

                if (System.Math.Abs(v.z) < largeThreshold)
                    z = (long)System.Math.Round(v.z * invEps);
                else
                {
                    mask |= 4;
                    z = BitConverter.SingleToInt32Bits(v.z);
                }

                largeMask = mask;
            }

            public bool Equals(QuantizedPosKey other) =>
                largeMask == other.largeMask && x == other.x && y == other.y && z == other.z;
            public override bool Equals(object obj) => obj is QuantizedPosKey other && Equals(other);
            public override int GetHashCode()
            {
                unchecked
                {
                    long h = x * 73856093L ^ y * 19349663L ^ z * 83492791L ^ ((long)largeMask * 2654435761L);
                    return (int)(h ^ (h >> 32));
                }
            }
        }

        private static bool IsFinite(Vector3 v) =>
            !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) ||
              float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));

        /// <summary>
        /// O(N) spatial-hashed coincident vertex grouping with 0.0001 precision (64-bit overflow-safe,
        /// with singleton groups for non-finite NaN/Infinity vertices).
        /// </summary>
        public static SharedVertex[] GetSharedVerticesWithPositions(IList<Vector3> positions)
        {
            if (positions == null)
                throw new ArgumentNullException(nameof(positions));
            int n = positions.Count;
            if (n == 0)
                return Array.Empty<SharedVertex>();

            var map = new Dictionary<QuantizedPosKey, int>(n);
            var groupCounts = new int[n];
            var vertToGroup = new int[n];
            int groupCount = 0;

            for (int i = 0; i < n; i++)
            {
                Vector3 p = positions[i];
                int g;
                if (!IsFinite(p))
                {
                    g = groupCount++;
                }
                else
                {
                    var key = new QuantizedPosKey(p);
                    if (!map.TryGetValue(key, out g))
                    {
                        g = groupCount++;
                        map[key] = g;
                    }
                }
                vertToGroup[i] = g;
                groupCounts[g]++;
            }

            var arrays = new int[groupCount][];
            var offsets = new int[groupCount];
            for (int g = 0; g < groupCount; g++)
                arrays[g] = new int[groupCounts[g]];

            for (int i = 0; i < n; i++)
            {
                int g = vertToGroup[i];
                arrays[g][offsets[g]++] = i;
            }

            var result = new SharedVertex[groupCount];
            for (int g = 0; g < groupCount; g++)
                result[g] = new SharedVertex(arrays[g], takeOwnership: true);

            return result;
        }

        internal static SharedVertex[] ToSharedVertices(Dictionary<int, int> lookup)
        {
            if (lookup == null || lookup.Count == 0)
                return Array.Empty<SharedVertex>();
            var groups = new Dictionary<int, List<int>>();
            foreach (var kv in lookup)
            {
                if (!groups.TryGetValue(kv.Value, out var list))
                {
                    list = new List<int>(4);
                    groups[kv.Value] = list;
                }
                list.Add(kv.Key);
            }
            var res = new SharedVertex[groups.Count];
            int idx = 0;
            foreach (var list in groups.Values)
                res[idx++] = new SharedVertex(list.ToArray(), takeOwnership: true);
            return res;
        }

        internal static SharedVertex[] SortedRemoveAndShift(Dictionary<int, int> lookup, List<int> remove)
        {
            if (remove == null || remove.Count == 0)
                return ToSharedVertices(lookup);

            remove.Sort();
            int write = 1;
            for (int i = 1; i < remove.Count; i++)
            {
                if (remove[i] != remove[write - 1])
                    remove[write++] = remove[i];
            }
            if (write < remove.Count)
                remove.RemoveRange(write, remove.Count - write);
            var groups = new Dictionary<int, List<int>>();

            foreach (var kv in lookup)
            {
                int pos = remove.BinarySearch(kv.Key);
                if (pos >= 0)
                    continue;
                int shift = ~pos;
                int newIdx = kv.Key - shift;
                if (!groups.TryGetValue(kv.Value, out var list))
                {
                    list = new List<int>(4);
                    groups[kv.Value] = list;
                }
                list.Add(newIdx);
            }

            var res = new SharedVertex[groups.Count];
            int idx = 0;
            foreach (var list in groups.Values)
                res[idx++] = new SharedVertex(list.ToArray(), takeOwnership: true);
            return res;
        }

        internal static void SetCoincident(ref Dictionary<int, int> lookup, IEnumerable<int> vertices)
        {
            if (lookup == null || vertices == null) return;
            int targetGroup = -1;
            int maxGroup = -1;
            foreach (var g in lookup.Values)
                if (g > maxGroup) maxGroup = g;

            var verts = new List<int>(vertices);
            if (verts.Count == 0) return;

            if (lookup.TryGetValue(verts[0], out int g0))
                targetGroup = g0;
            else
                targetGroup = maxGroup + 1;

            var groupsToMerge = new HashSet<int>();
            for (int i = 0; i < verts.Count; i++)
            {
                if (lookup.TryGetValue(verts[i], out int g))
                    groupsToMerge.Add(g);
                lookup[verts[i]] = targetGroup;
            }

            if (groupsToMerge.Count > 1)
            {
                var keys = new List<int>(lookup.Keys);
                for (int i = 0; i < keys.Count; i++)
                {
                    if (groupsToMerge.Contains(lookup[keys[i]]))
                        lookup[keys[i]] = targetGroup;
                }
            }
        }
    }
}
