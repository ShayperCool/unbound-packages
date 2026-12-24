using System;
using System.Collections.Generic;

namespace UnityEngine.ProBuilder
{
    [Serializable]
    public struct Edge : IEquatable<Edge>
    {
        public int a;
        public int b;

        public static readonly Edge Empty = new Edge(-1, -1);

        public Edge(int a, int b)
        {
            this.a = a;
            this.b = b;
        }

        public bool IsValid() => a > -1 && b > -1 && a != b;

        public override string ToString() => $"[{a}, {b}]";

        public bool Equals(Edge other) => (a == other.a && b == other.b) || (a == other.b && b == other.a);

        public override bool Equals(object obj) => obj is Edge other && Equals(other);

        public override int GetHashCode()
        {
            int lo = a < b ? a : b;
            int hi = a < b ? b : a;
            unchecked
            {
                return (lo * 397) ^ hi;
            }
        }

        public static Edge operator +(Edge a, Edge b) => new Edge(a.a + b.a, a.b + b.b);
        public static Edge operator -(Edge a, Edge b) => new Edge(a.a - b.a, a.b - b.b);
        public static Edge operator +(Edge a, int b) => new Edge(a.a + b, a.b + b);
        public static Edge operator -(Edge a, int b) => new Edge(a.a - b, a.b - b);
        public static bool operator ==(Edge a, Edge b) => a.Equals(b);
        public static bool operator !=(Edge a, Edge b) => !a.Equals(b);

        public static Edge Add(Edge a, Edge b) => a + b;
        public static Edge Subtract(Edge a, Edge b) => a - b;

        public bool Equals(Edge other, Dictionary<int, int> lookup)
        {
            if (lookup == null)
                return Equals(other);
            int ca = lookup.TryGetValue(a, out int va) ? va : a;
            int cb = lookup.TryGetValue(b, out int vb) ? vb : b;
            int oca = lookup.TryGetValue(other.a, out int ova) ? ova : other.a;
            int ocb = lookup.TryGetValue(other.b, out int ovb) ? ovb : other.b;
            return (ca == oca && cb == ocb) || (ca == ocb && cb == oca);
        }

        public bool Contains(int index) => a == index || b == index;
        public bool Contains(Edge other) => a == other.a || a == other.b || b == other.a || b == other.b;
    }

    public struct EdgeLookup : IEquatable<EdgeLookup>
    {
        private Edge m_Local;
        private Edge m_Common;

        public Edge local { get => m_Local; set => m_Local = value; }
        public Edge common { get => m_Common; set => m_Common = value; }

        public EdgeLookup(Edge common, Edge local)
        {
            m_Common = common;
            m_Local = local;
        }

        public EdgeLookup(int cx, int cy, int x, int y)
        {
            m_Common = new Edge(cx, cy);
            m_Local = new Edge(x, y);
        }

        public bool Equals(EdgeLookup other) => m_Common.Equals(other.m_Common);
        public override bool Equals(object obj) => obj is EdgeLookup other && Equals(other);
        public override int GetHashCode() => m_Common.GetHashCode();

        public static bool operator ==(EdgeLookup a, EdgeLookup b) => a.Equals(b);
        public static bool operator !=(EdgeLookup a, EdgeLookup b) => !a.Equals(b);

        public override string ToString() => $"Common: {m_Common}, Local: {m_Local}";

        public static IEnumerable<EdgeLookup> GetEdgeLookup(IEnumerable<Edge> edges, Dictionary<int, int> lookup)
        {
            if (edges == null) yield break;
            foreach (var e in edges)
            {
                int ca = lookup != null && lookup.TryGetValue(e.a, out int va) ? va : e.a;
                int cb = lookup != null && lookup.TryGetValue(e.b, out int vb) ? vb : e.b;
                yield return new EdgeLookup(new Edge(ca, cb), e);
            }
        }

        public static HashSet<EdgeLookup> GetEdgeLookupHashSet(IEnumerable<Edge> edges, Dictionary<int, int> lookup)
        {
            var set = new HashSet<EdgeLookup>();
            if (edges == null) return set;
            foreach (var e in edges)
            {
                int ca = lookup != null && lookup.TryGetValue(e.a, out int va) ? va : e.a;
                int cb = lookup != null && lookup.TryGetValue(e.b, out int vb) ? vb : e.b;
                set.Add(new EdgeLookup(new Edge(ca, cb), e));
            }
            return set;
        }
    }
}
