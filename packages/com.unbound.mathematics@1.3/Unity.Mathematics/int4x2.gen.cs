// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct int4x2 : IEquatable<int4x2>, IFormattable
    {
        public int4 c0;
        public int4 c1;
        public static readonly int4x2 zero;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x2(bool v)
        {
            this.c0 = new int4(v);
            this.c1 = new int4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x2(double v)
        {
            this.c0 = new int4(v);
            this.c1 = new int4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x2(int v)
        {
            this.c0 = new int4(v);
            this.c1 = new int4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x2(int m00, int m01, int m10, int m11, int m20, int m21, int m30, int m31)
        {
            this.c0 = new int4(m00, m10, m20, m30);
            this.c1 = new int4(m01, m11, m21, m31);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x2(float v)
        {
            this.c0 = new int4(v);
            this.c1 = new int4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x2(uint v)
        {
            this.c0 = new int4(v);
            this.c1 = new int4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x2(bool4x2 v)
        {
            this.c0 = new int4(v.c0);
            this.c1 = new int4(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x2(double4x2 v)
        {
            this.c0 = new int4(v.c0);
            this.c1 = new int4(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x2(float4x2 v)
        {
            this.c0 = new int4(v.c0);
            this.c1 = new int4(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x2(int4 c0, int4 c1)
        {
            this.c0 = c0;
            this.c1 = c1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x2(uint4x2 v)
        {
            this.c0 = new int4(v.c0);
            this.c1 = new int4(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator +(int lhs, int4x2 rhs) { return new int4x2(lhs + rhs.c0, lhs + rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator +(int4x2 lhs, int rhs) { return new int4x2(lhs.c0 + rhs, lhs.c1 + rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator +(int4x2 lhs, int4x2 rhs) { return new int4x2(lhs.c0 + rhs.c0, lhs.c1 + rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator &(int lhs, int4x2 rhs) { return new int4x2(lhs & rhs.c0, lhs & rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator &(int4x2 lhs, int rhs) { return new int4x2(lhs.c0 & rhs, lhs.c1 & rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator &(int4x2 lhs, int4x2 rhs) { return new int4x2(lhs.c0 & rhs.c0, lhs.c1 & rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator |(int lhs, int4x2 rhs) { return new int4x2(lhs | rhs.c0, lhs | rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator |(int4x2 lhs, int rhs) { return new int4x2(lhs.c0 | rhs, lhs.c1 | rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator |(int4x2 lhs, int4x2 rhs) { return new int4x2(lhs.c0 | rhs.c0, lhs.c1 | rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator --(int4x2 val) { return new int4x2(--val.c0, --val.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator /(int lhs, int4x2 rhs) { return new int4x2(lhs / rhs.c0, lhs / rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator /(int4x2 lhs, int rhs) { return new int4x2(lhs.c0 / rhs, lhs.c1 / rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator /(int4x2 lhs, int4x2 rhs) { return new int4x2(lhs.c0 / rhs.c0, lhs.c1 / rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator ==(int lhs, int4x2 rhs) { return new bool4x2(lhs == rhs.c0, lhs == rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator ==(int4x2 lhs, int rhs) { return new bool4x2(lhs.c0 == rhs, lhs.c1 == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator ==(int4x2 lhs, int4x2 rhs) { return new bool4x2(lhs.c0 == rhs.c0, lhs.c1 == rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator ^(int lhs, int4x2 rhs) { return new int4x2(lhs ^ rhs.c0, lhs ^ rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator ^(int4x2 lhs, int rhs) { return new int4x2(lhs.c0 ^ rhs, lhs.c1 ^ rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator ^(int4x2 lhs, int4x2 rhs) { return new int4x2(lhs.c0 ^ rhs.c0, lhs.c1 ^ rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int4x2(bool v) => new int4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int4x2(double v) => new int4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int4x2(float v) => new int4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int4x2(uint v) => new int4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int4x2(bool4x2 v) => new int4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int4x2(double4x2 v) => new int4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int4x2(float4x2 v) => new int4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int4x2(uint4x2 v) => new int4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator >(int lhs, int4x2 rhs) { return new bool4x2(lhs > rhs.c0, lhs > rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator >(int4x2 lhs, int rhs) { return new bool4x2(lhs.c0 > rhs, lhs.c1 > rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator >(int4x2 lhs, int4x2 rhs) { return new bool4x2(lhs.c0 > rhs.c0, lhs.c1 > rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator >=(int lhs, int4x2 rhs) { return new bool4x2(lhs >= rhs.c0, lhs >= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator >=(int4x2 lhs, int rhs) { return new bool4x2(lhs.c0 >= rhs, lhs.c1 >= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator >=(int4x2 lhs, int4x2 rhs) { return new bool4x2(lhs.c0 >= rhs.c0, lhs.c1 >= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator int4x2(int v) => new int4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator ++(int4x2 val) { return new int4x2(++val.c0, ++val.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator !=(int lhs, int4x2 rhs) { return new bool4x2(lhs != rhs.c0, lhs != rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator !=(int4x2 lhs, int rhs) { return new bool4x2(lhs.c0 != rhs, lhs.c1 != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator !=(int4x2 lhs, int4x2 rhs) { return new bool4x2(lhs.c0 != rhs.c0, lhs.c1 != rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator <<(int4x2 x, int n) { return new int4x2(x.c0 << n, x.c1 << n); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator <(int lhs, int4x2 rhs) { return new bool4x2(lhs < rhs.c0, lhs < rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator <(int4x2 lhs, int rhs) { return new bool4x2(lhs.c0 < rhs, lhs.c1 < rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator <(int4x2 lhs, int4x2 rhs) { return new bool4x2(lhs.c0 < rhs.c0, lhs.c1 < rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator <=(int lhs, int4x2 rhs) { return new bool4x2(lhs <= rhs.c0, lhs <= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator <=(int4x2 lhs, int rhs) { return new bool4x2(lhs.c0 <= rhs, lhs.c1 <= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator <=(int4x2 lhs, int4x2 rhs) { return new bool4x2(lhs.c0 <= rhs.c0, lhs.c1 <= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator %(int lhs, int4x2 rhs) { return new int4x2(lhs % rhs.c0, lhs % rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator %(int4x2 lhs, int rhs) { return new int4x2(lhs.c0 % rhs, lhs.c1 % rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator %(int4x2 lhs, int4x2 rhs) { return new int4x2(lhs.c0 % rhs.c0, lhs.c1 % rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator *(int lhs, int4x2 rhs) { return new int4x2(lhs * rhs.c0, lhs * rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator *(int4x2 lhs, int rhs) { return new int4x2(lhs.c0 * rhs, lhs.c1 * rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator *(int4x2 lhs, int4x2 rhs) { return new int4x2(lhs.c0 * rhs.c0, lhs.c1 * rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator ~(int4x2 val) { return new int4x2(~val.c0, ~val.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator >>(int4x2 x, int n) { return new int4x2(x.c0 >> n, x.c1 >> n); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator -(int lhs, int4x2 rhs) { return new int4x2(lhs - rhs.c0, lhs - rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator -(int4x2 lhs, int rhs) { return new int4x2(lhs.c0 - rhs, lhs.c1 - rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator -(int4x2 lhs, int4x2 rhs) { return new int4x2(lhs.c0 - rhs.c0, lhs.c1 - rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator -(int4x2 val) { return new int4x2(-val.c0, -val.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 operator +(int4x2 val) { return val; }

        public unsafe ref int4 this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 2) throw new ArgumentException("index must be between[0...1]");
#endif
                fixed (int4x2* array = &this) { return ref ((int4*)array)[index]; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(int4x2 rhs) => c0.Equals(rhs.c0) && c1.Equals(rhs.c1);

        public override bool Equals(object o) => o is int4x2 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("int4x2({0}, {1},  {2}, {3},  {4}, {5},  {6}, {7})", c0.x, c1.x, c0.y, c1.y, c0.z, c1.z, c0.w, c1.w);
        public string ToString(string format, IFormatProvider formatProvider) => string.Format("int4x2({0}, {1},  {2}, {3},  {4}, {5},  {6}, {7})", c0.x.ToString(format, formatProvider), c1.x.ToString(format, formatProvider), c0.y.ToString(format, formatProvider), c1.y.ToString(format, formatProvider), c0.z.ToString(format, formatProvider), c1.z.ToString(format, formatProvider), c0.w.ToString(format, formatProvider), c1.w.ToString(format, formatProvider));
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 int4x2(bool v) => new int4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 int4x2(double v) => new int4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 int4x2(int v) => new int4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 int4x2(int m00, int m01, int m10, int m11, int m20, int m21, int m30, int m31) => new int4x2(m00, m01, m10, m11, m20, m21, m30, m31);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 int4x2(float v) => new int4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 int4x2(uint v) => new int4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 int4x2(bool4x2 v) => new int4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 int4x2(double4x2 v) => new int4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 int4x2(float4x2 v) => new int4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 int4x2(int4 c0, int4 c1) => new int4x2(c0, c1);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x2 int4x2(uint4x2 v) => new int4x2(v);
    }
}
