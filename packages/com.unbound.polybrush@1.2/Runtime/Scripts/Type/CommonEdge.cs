// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;

namespace UnityEngine.Polybrush
{
    public struct CommonEdge : IEquatable<CommonEdge>
    {
        internal PolyEdge edge;
        internal PolyEdge common;

        internal int x => edge.x;
        internal int y => edge.y;
        internal int cx => common.x;
        internal int cy => common.y;

        internal CommonEdge(int _x, int _y, int _cx, int _cy)
        {
            edge = new PolyEdge(_x, _y);
            common = new PolyEdge(_cx, _cy);
        }

        public bool Equals(CommonEdge b)
        {
            return common.Equals(b.common);
        }

        public override bool Equals(object b)
        {
            return b is CommonEdge other && Equals(other);
        }

        public override int GetHashCode()
        {
            return common.GetHashCode();
        }

        public override string ToString()
        {
            return $"{{ {{{edge.x}:{common.x}}}, {{{edge.y}:{common.y}}} }}";
        }

        public static bool operator ==(CommonEdge a, CommonEdge b)
        {
            return a.Equals(b);
        }

        public static bool operator !=(CommonEdge a, CommonEdge b)
        {
            return !a.Equals(b);
        }
    }
}
