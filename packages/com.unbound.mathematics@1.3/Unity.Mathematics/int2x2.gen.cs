// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct int2x2 : IEquatable<int2x2>, IFormattable
    {
        public int2 c0;
        public int2 c1;
        public static readonly int2x2 identity = new int2x2(new int2(1, 0), new int2(0, 1));
        public static readonly int2x2 zero;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2x2(bool v)
        {
            this.c0 = new int2(v);
            this.c1 = new int2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2x2(double v)
        {
            this.c0 = new int2(v);
            this.c1 = new int2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2x2(int v)
        {
            this.c0 = new int2(v);
            this.c1 = new int2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2x2(int m00, int m01, int m10, int m11)
        {
            this.c0 = new int2(m00, m10);
            this.c1 = new int2(m01, m11);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2x2(float v)
        {
            this.c0 = new int2(v);
            this.c1 = new int2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2x2(uint v)
        {
            this.c0 = new int2(v);
            this.c1 = new int2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2x2(bool2x2 v)
        {
            this.c0 = new int2(v.c0);
            this.c1 = new int2(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2x2(double2x2 v)
        {
            this.c0 = new int2(v.c0);
            this.c1 = new int2(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2x2(float2x2 v)
        {
            this.c0 = new int2(v.c0);
            this.c1 = new int2(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2x2(int2 c0, int2 c1)
        {
            this.c0 = c0;
            this.c1 = c1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2x2(uint2x2 v)
        {
            this.c0 = new int2(v.c0);
            this.c1 = new int2(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator +(int lhs, int2x2 rhs) { return new int2x2(lhs + rhs.c0, lhs + rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator +(int2x2 lhs, int rhs) { return new int2x2(lhs.c0 + rhs, lhs.c1 + rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator +(int2x2 lhs, int2x2 rhs) { return new int2x2(lhs.c0 + rhs.c0, lhs.c1 + rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator &(int lhs, int2x2 rhs) { return new int2x2(lhs & rhs.c0, lhs & rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator &(int2x2 lhs, int rhs) { return new int2x2(lhs.c0 & rhs, lhs.c1 & rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator &(int2x2 lhs, int2x2 rhs) { return new int2x2(lhs.c0 & rhs.c0, lhs.c1 & rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator |(int lhs, int2x2 rhs) { return new int2x2(lhs | rhs.c0, lhs | rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator |(int2x2 lhs, int rhs) { return new int2x2(lhs.c0 | rhs, lhs.c1 | rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator |(int2x2 lhs, int2x2 rhs) { return new int2x2(lhs.c0 | rhs.c0, lhs.c1 | rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator --(int2x2 val) { return new int2x2(--val.c0, --val.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator /(int lhs, int2x2 rhs) { return new int2x2(lhs / rhs.c0, lhs / rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator /(int2x2 lhs, int rhs) { return new int2x2(lhs.c0 / rhs, lhs.c1 / rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator /(int2x2 lhs, int2x2 rhs) { return new int2x2(lhs.c0 / rhs.c0, lhs.c1 / rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator ==(int lhs, int2x2 rhs) { return new bool2x2(lhs == rhs.c0, lhs == rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator ==(int2x2 lhs, int rhs) { return new bool2x2(lhs.c0 == rhs, lhs.c1 == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator ==(int2x2 lhs, int2x2 rhs) { return new bool2x2(lhs.c0 == rhs.c0, lhs.c1 == rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator ^(int lhs, int2x2 rhs) { return new int2x2(lhs ^ rhs.c0, lhs ^ rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator ^(int2x2 lhs, int rhs) { return new int2x2(lhs.c0 ^ rhs, lhs.c1 ^ rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator ^(int2x2 lhs, int2x2 rhs) { return new int2x2(lhs.c0 ^ rhs.c0, lhs.c1 ^ rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int2x2(bool v) => new int2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int2x2(double v) => new int2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int2x2(float v) => new int2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int2x2(uint v) => new int2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int2x2(bool2x2 v) => new int2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int2x2(double2x2 v) => new int2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int2x2(float2x2 v) => new int2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int2x2(uint2x2 v) => new int2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator >(int lhs, int2x2 rhs) { return new bool2x2(lhs > rhs.c0, lhs > rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator >(int2x2 lhs, int rhs) { return new bool2x2(lhs.c0 > rhs, lhs.c1 > rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator >(int2x2 lhs, int2x2 rhs) { return new bool2x2(lhs.c0 > rhs.c0, lhs.c1 > rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator >=(int lhs, int2x2 rhs) { return new bool2x2(lhs >= rhs.c0, lhs >= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator >=(int2x2 lhs, int rhs) { return new bool2x2(lhs.c0 >= rhs, lhs.c1 >= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator >=(int2x2 lhs, int2x2 rhs) { return new bool2x2(lhs.c0 >= rhs.c0, lhs.c1 >= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator int2x2(int v) => new int2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator ++(int2x2 val) { return new int2x2(++val.c0, ++val.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator !=(int lhs, int2x2 rhs) { return new bool2x2(lhs != rhs.c0, lhs != rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator !=(int2x2 lhs, int rhs) { return new bool2x2(lhs.c0 != rhs, lhs.c1 != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator !=(int2x2 lhs, int2x2 rhs) { return new bool2x2(lhs.c0 != rhs.c0, lhs.c1 != rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator <<(int2x2 x, int n) { return new int2x2(x.c0 << n, x.c1 << n); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator <(int lhs, int2x2 rhs) { return new bool2x2(lhs < rhs.c0, lhs < rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator <(int2x2 lhs, int rhs) { return new bool2x2(lhs.c0 < rhs, lhs.c1 < rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator <(int2x2 lhs, int2x2 rhs) { return new bool2x2(lhs.c0 < rhs.c0, lhs.c1 < rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator <=(int lhs, int2x2 rhs) { return new bool2x2(lhs <= rhs.c0, lhs <= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator <=(int2x2 lhs, int rhs) { return new bool2x2(lhs.c0 <= rhs, lhs.c1 <= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator <=(int2x2 lhs, int2x2 rhs) { return new bool2x2(lhs.c0 <= rhs.c0, lhs.c1 <= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator %(int lhs, int2x2 rhs) { return new int2x2(lhs % rhs.c0, lhs % rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator %(int2x2 lhs, int rhs) { return new int2x2(lhs.c0 % rhs, lhs.c1 % rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator %(int2x2 lhs, int2x2 rhs) { return new int2x2(lhs.c0 % rhs.c0, lhs.c1 % rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator *(int lhs, int2x2 rhs) { return new int2x2(lhs * rhs.c0, lhs * rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator *(int2x2 lhs, int rhs) { return new int2x2(lhs.c0 * rhs, lhs.c1 * rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator *(int2x2 lhs, int2x2 rhs) { return new int2x2(lhs.c0 * rhs.c0, lhs.c1 * rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator ~(int2x2 val) { return new int2x2(~val.c0, ~val.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator >>(int2x2 x, int n) { return new int2x2(x.c0 >> n, x.c1 >> n); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator -(int lhs, int2x2 rhs) { return new int2x2(lhs - rhs.c0, lhs - rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator -(int2x2 lhs, int rhs) { return new int2x2(lhs.c0 - rhs, lhs.c1 - rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator -(int2x2 lhs, int2x2 rhs) { return new int2x2(lhs.c0 - rhs.c0, lhs.c1 - rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator -(int2x2 val) { return new int2x2(-val.c0, -val.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 operator +(int2x2 val) { return val; }

        public unsafe ref int2 this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 2) throw new ArgumentException("index must be between[0...1]");
#endif
                fixed (int2x2* array = &this) { return ref ((int2*)array)[index]; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(int2x2 rhs) => c0.Equals(rhs.c0) && c1.Equals(rhs.c1);

        public override bool Equals(object o) => o is int2x2 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("int2x2({0}, {1},  {2}, {3})", c0.x, c1.x, c0.y, c1.y);
        public string ToString(string format, IFormatProvider formatProvider) => string.Format("int2x2({0}, {1},  {2}, {3})", c0.x.ToString(format, formatProvider), c1.x.ToString(format, formatProvider), c0.y.ToString(format, formatProvider), c1.y.ToString(format, formatProvider));
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 int2x2(bool v) => new int2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 int2x2(double v) => new int2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 int2x2(int v) => new int2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 int2x2(int m00, int m01, int m10, int m11) => new int2x2(m00, m01, m10, m11);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 int2x2(float v) => new int2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 int2x2(uint v) => new int2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 int2x2(bool2x2 v) => new int2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 int2x2(double2x2 v) => new int2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 int2x2(float2x2 v) => new int2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 int2x2(int2 c0, int2 c1) => new int2x2(c0, c1);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2x2 int2x2(uint2x2 v) => new int2x2(v);
    }
}
