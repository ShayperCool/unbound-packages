// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct bool2x2 : IEquatable<bool2x2>
    {
        public bool2 c0;
        public bool2 c1;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool2x2(bool v)
        {
            this.c0 = new bool2(v);
            this.c1 = new bool2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool2x2(bool m00, bool m01, bool m10, bool m11)
        {
            this.c0 = new bool2(m00, m10);
            this.c1 = new bool2(m01, m11);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool2x2(bool2 c0, bool2 c1)
        {
            this.c0 = c0;
            this.c1 = c1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator &(bool lhs, bool2x2 rhs) { return new bool2x2(lhs & rhs.c0, lhs & rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator &(bool2x2 lhs, bool rhs) { return new bool2x2(lhs.c0 & rhs, lhs.c1 & rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator &(bool2x2 lhs, bool2x2 rhs) { return new bool2x2(lhs.c0 & rhs.c0, lhs.c1 & rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator |(bool lhs, bool2x2 rhs) { return new bool2x2(lhs | rhs.c0, lhs | rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator |(bool2x2 lhs, bool rhs) { return new bool2x2(lhs.c0 | rhs, lhs.c1 | rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator |(bool2x2 lhs, bool2x2 rhs) { return new bool2x2(lhs.c0 | rhs.c0, lhs.c1 | rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator ==(bool lhs, bool2x2 rhs) { return new bool2x2(lhs == rhs.c0, lhs == rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator ==(bool2x2 lhs, bool rhs) { return new bool2x2(lhs.c0 == rhs, lhs.c1 == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator ==(bool2x2 lhs, bool2x2 rhs) { return new bool2x2(lhs.c0 == rhs.c0, lhs.c1 == rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator ^(bool lhs, bool2x2 rhs) { return new bool2x2(lhs ^ rhs.c0, lhs ^ rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator ^(bool2x2 lhs, bool rhs) { return new bool2x2(lhs.c0 ^ rhs, lhs.c1 ^ rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator ^(bool2x2 lhs, bool2x2 rhs) { return new bool2x2(lhs.c0 ^ rhs.c0, lhs.c1 ^ rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator bool2x2(bool v) => new bool2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator !=(bool lhs, bool2x2 rhs) { return new bool2x2(lhs != rhs.c0, lhs != rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator !=(bool2x2 lhs, bool rhs) { return new bool2x2(lhs.c0 != rhs, lhs.c1 != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator !=(bool2x2 lhs, bool2x2 rhs) { return new bool2x2(lhs.c0 != rhs.c0, lhs.c1 != rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator !(bool2x2 val) { return new bool2x2(!val.c0, !val.c1); }

        public unsafe ref bool2 this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 2) throw new ArgumentException("index must be between[0...1]");
#endif
                fixed (bool2x2* array = &this) { return ref ((bool2*)array)[index]; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(bool2x2 rhs) => c0.Equals(rhs.c0) && c1.Equals(rhs.c1);

        public override bool Equals(object o) => o is bool2x2 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("bool2x2({0}, {1},  {2}, {3})", c0.x, c1.x, c0.y, c1.y);
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 bool2x2(bool v) => new bool2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 bool2x2(bool m00, bool m01, bool m10, bool m11) => new bool2x2(m00, m01, m10, m11);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 bool2x2(bool2 c0, bool2 c1) => new bool2x2(c0, c1);
    }
}
