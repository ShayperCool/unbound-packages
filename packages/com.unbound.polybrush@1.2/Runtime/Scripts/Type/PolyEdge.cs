// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;

namespace UnityEngine.Polybrush
{
    public struct PolyEdge : IEquatable<PolyEdge>
    {
        internal int x;
        internal int y;

        internal PolyEdge(int _x, int _y)
        {
            x = _x;
            y = _y;
        }

        public bool Equals(PolyEdge p)
        {
            return (x == p.x && y == p.y) || (x == p.y && y == p.x);
        }

        public override bool Equals(object b)
        {
            return b is PolyEdge other && Equals(other);
        }

        public override int GetHashCode()
        {
            int a = x < y ? x : y;
            int b = x < y ? y : x;
            unchecked
            {
                return (a * 397) ^ b;
            }
        }

        public override string ToString()
        {
            return $"{{{{{x},{y}}}}}";
        }

        public static bool operator ==(PolyEdge a, PolyEdge b)
        {
            return a.Equals(b);
        }

        public static bool operator !=(PolyEdge a, PolyEdge b)
        {
            return !a.Equals(b);
        }
    }
}
