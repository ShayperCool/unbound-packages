// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;

namespace UnityEngine.Polybrush
{
    internal struct ColorMask
    {
        internal bool r;
        internal bool g;
        internal bool b;
        internal bool a;

        internal ColorMask(bool r, bool g, bool b, bool a)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = a;
        }

        internal static ColorMask All => new ColorMask(true, true, true, true);

        internal Vector4 ToVector4()
        {
            return new Vector4(r ? 1f : 0f, g ? 1f : 0f, b ? 1f : 0f, a ? 1f : 0f);
        }

        internal Color Apply(Color original, Color painted)
        {
            return new Color(
                r ? painted.r : original.r,
                g ? painted.g : original.g,
                b ? painted.b : original.b,
                a ? painted.a : original.a);
        }
    }
}
