using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine.ProBuilder
{
    public sealed class WingedEdge : IEquatable<WingedEdge>
    {
        public EdgeLookup edge { get; internal set; }
        public Face face { get; internal set; }
        public WingedEdge next { get; internal set; }
        public WingedEdge previous { get; internal set; }
        public WingedEdge opposite { get; internal set; }

        private static readonly Dictionary<Edge, WingedEdge> s_OppositeEdgeDictionary = new Dictionary<Edge, WingedEdge>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetStaticCaches()
        {
            s_OppositeEdgeDictionary.Clear();
        }

        internal WingedEdge() { }

        public bool Equals(WingedEdge other) => !ReferenceEquals(other, null) && edge.local.Equals(other.edge.local);
        public override bool Equals(object obj) => obj is WingedEdge other && Equals(other);
        public override int GetHashCode() => edge.local.GetHashCode();

        public int Count()
        {
            var cur = this;
            int count = 0;
            do
            {
                count++;
                cur = cur.next;
            } while (cur != null && !ReferenceEquals(cur, this) && count < 65536);
            return count;
        }

        public override string ToString() => $"Common: {edge.common} Local: {edge.local} Face: {face}";

        public WingedEdge GetAdjacentEdgeWithCommonIndex(int common)
        {
            if (next != null && next.edge.common.Contains(common))
                return next;
            if (previous != null && previous.edge.common.Contains(common))
                return previous;
            return null;
        }

        public static List<Edge> SortEdgesByAdjacency(Face face)
        {
            if (face == null || face.edgesInternal == null)
                return new List<Edge>();
            var list = new List<Edge>(face.edgesInternal);
            SortEdgesByAdjacency(list);
            return list;
        }

        public static void SortEdgesByAdjacency(List<Edge> edges)
        {
            if (edges == null || edges.Count < 2)
                return;

            for (int i = 1; i < edges.Count; i++)
            {
                int prevB = edges[i - 1].b;
                for (int j = i; j < edges.Count; j++)
                {
                    if (edges[j].a == prevB)
                    {
                        var tmp = edges[i];
                        edges[i] = edges[j];
                        edges[j] = tmp;
                        break;
                    }
                    if (edges[j].b == prevB)
                    {
                        var flipped = new Edge(edges[j].b, edges[j].a);
                        edges[j] = edges[i];
                        edges[i] = flipped;
                        break;
                    }
                }
            }
        }

        public static Dictionary<int, List<WingedEdge>> GetSpokes(List<WingedEdge> wings)
        {
            if (wings == null)
                throw new ArgumentNullException(nameof(wings));
            var spokes = new Dictionary<int, List<WingedEdge>>();
            for (int i = 0; i < wings.Count; i++)
            {
                var w = wings[i];
                AddSpoke(spokes, w.edge.common.a, w);
                AddSpoke(spokes, w.edge.common.b, w);
            }
            return spokes;
        }

        private static void AddSpoke(Dictionary<int, List<WingedEdge>> spokes, int commonIdx, WingedEdge w)
        {
            if (!spokes.TryGetValue(commonIdx, out var list))
            {
                list = new List<WingedEdge>(4);
                spokes[commonIdx] = list;
            }
            list.Add(w);
        }

        public static List<WingedEdge> GetWingedEdges(ProBuilderMesh mesh, bool oneWingPerFace = false)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            return GetWingedEdges(mesh, mesh.facesInternal, oneWingPerFace);
        }

        public static List<WingedEdge> GetWingedEdges(ProBuilderMesh mesh, IEnumerable<Face> faces, bool oneWingPerFace = false)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (faces == null) throw new ArgumentNullException(nameof(faces));

            var lookup = mesh.sharedVertexLookup;
            var wings = new List<WingedEdge>();
            s_OppositeEdgeDictionary.Clear();

            foreach (var face in faces)
            {
                if (face == null) continue;
                var edges = SortEdgesByAdjacency(face);
                int count = edges.Count;
                if (count == 0) continue;

                WingedEdge first = null;
                WingedEdge prev = null;

                for (int i = 0; i < count; i++)
                {
                    var e = edges[i];
                    int ca = lookup.TryGetValue(e.a, out int va) ? va : e.a;
                    int cb = lookup.TryGetValue(e.b, out int vb) ? vb : e.b;
                    var w = new WingedEdge
                    {
                        edge = new EdgeLookup(new Edge(ca, cb), e),
                        face = face
                    };

                    if (first == null) first = w;
                    if (prev != null)
                    {
                        prev.next = w;
                        w.previous = prev;
                    }
                    prev = w;

                    if (s_OppositeEdgeDictionary.TryGetValue(w.edge.common, out var opp))
                    {
                        opp.opposite = w;
                        w.opposite = opp;
                    }
                    else
                    {
                        s_OppositeEdgeDictionary[w.edge.common] = w;
                    }

                    if (!oneWingPerFace || i == 0)
                        wings.Add(w);
                }

                if (first != null && prev != null)
                {
                    prev.next = first;
                    first.previous = prev;
                }
            }

            s_OppositeEdgeDictionary.Clear();
            return wings;
        }
    }

    public sealed class WingedEdgeEnumerator : IEnumerator<WingedEdge>
    {
        private readonly WingedEdge m_Start;
        private WingedEdge m_Current;

        public WingedEdge Current => m_Current;
        object IEnumerator.Current => m_Current;

        public WingedEdgeEnumerator(WingedEdge start)
        {
            m_Start = start;
            m_Current = null;
        }

        public bool MoveNext()
        {
            if (m_Start == null) return false;
            if (m_Current == null)
            {
                m_Current = m_Start;
                return true;
            }
            m_Current = m_Current.next;
            return m_Current != null && !ReferenceEquals(m_Current, m_Start);
        }

        public void Reset() => m_Current = null;
        public void Dispose() { }
    }
}
