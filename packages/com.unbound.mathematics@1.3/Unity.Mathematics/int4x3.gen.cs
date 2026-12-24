// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct int4x3 : IEquatable<int4x3>, IFormattable
    {
        public int4 c0;
        public int4 c1;
        public int4 c2;
        public static readonly int4x3 zero;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x3(bool v)
        {
            this.c0 = new int4(v);
            this.c1 = new int4(v);
            this.c2 = new int4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x3(double v)
        {
            this.c0 = new int4(v);
            this.c1 = new int4(v);
            this.c2 = new int4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x3(int v)
        {
            this.c0 = new int4(v);
            this.c1 = new int4(v);
            this.c2 = new int4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x3(int m00, int m01, int m02, int m10, int m11, int m12, int m20, int m21, int m22, int m30, int m31, int m32)
        {
            this.c0 = new int4(m00, m10, m20, m30);
            this.c1 = new int4(m01, m11, m21, m31);
            this.c2 = new int4(m02, m12, m22, m32);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x3(float v)
        {
            this.c0 = new int4(v);
            this.c1 = new int4(v);
            this.c2 = new int4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x3(uint v)
        {
            this.c0 = new int4(v);
            this.c1 = new int4(v);
            this.c2 = new int4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x3(bool4x3 v)
        {
            this.c0 = new int4(v.c0);
            this.c1 = new int4(v.c1);
            this.c2 = new int4(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x3(double4x3 v)
        {
            this.c0 = new int4(v.c0);
            this.c1 = new int4(v.c1);
            this.c2 = new int4(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x3(float4x3 v)
        {
            this.c0 = new int4(v.c0);
            this.c1 = new int4(v.c1);
            this.c2 = new int4(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x3(int4 c0, int4 c1, int4 c2)
        {
            this.c0 = c0;
            this.c1 = c1;
            this.c2 = c2;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4x3(uint4x3 v)
        {
            this.c0 = new int4(v.c0);
            this.c1 = new int4(v.c1);
            this.c2 = new int4(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator +(int lhs, int4x3 rhs) { return new int4x3(lhs + rhs.c0, lhs + rhs.c1, lhs + rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator +(int4x3 lhs, int rhs) { return new int4x3(lhs.c0 + rhs, lhs.c1 + rhs, lhs.c2 + rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator +(int4x3 lhs, int4x3 rhs) { return new int4x3(lhs.c0 + rhs.c0, lhs.c1 + rhs.c1, lhs.c2 + rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator &(int lhs, int4x3 rhs) { return new int4x3(lhs & rhs.c0, lhs & rhs.c1, lhs & rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator &(int4x3 lhs, int rhs) { return new int4x3(lhs.c0 & rhs, lhs.c1 & rhs, lhs.c2 & rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator &(int4x3 lhs, int4x3 rhs) { return new int4x3(lhs.c0 & rhs.c0, lhs.c1 & rhs.c1, lhs.c2 & rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator |(int lhs, int4x3 rhs) { return new int4x3(lhs | rhs.c0, lhs | rhs.c1, lhs | rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator |(int4x3 lhs, int rhs) { return new int4x3(lhs.c0 | rhs, lhs.c1 | rhs, lhs.c2 | rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator |(int4x3 lhs, int4x3 rhs) { return new int4x3(lhs.c0 | rhs.c0, lhs.c1 | rhs.c1, lhs.c2 | rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator --(int4x3 val) { return new int4x3(--val.c0, --val.c1, --val.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator /(int lhs, int4x3 rhs) { return new int4x3(lhs / rhs.c0, lhs / rhs.c1, lhs / rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator /(int4x3 lhs, int rhs) { return new int4x3(lhs.c0 / rhs, lhs.c1 / rhs, lhs.c2 / rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator /(int4x3 lhs, int4x3 rhs) { return new int4x3(lhs.c0 / rhs.c0, lhs.c1 / rhs.c1, lhs.c2 / rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator ==(int lhs, int4x3 rhs) { return new bool4x3(lhs == rhs.c0, lhs == rhs.c1, lhs == rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator ==(int4x3 lhs, int rhs) { return new bool4x3(lhs.c0 == rhs, lhs.c1 == rhs, lhs.c2 == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator ==(int4x3 lhs, int4x3 rhs) { return new bool4x3(lhs.c0 == rhs.c0, lhs.c1 == rhs.c1, lhs.c2 == rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator ^(int lhs, int4x3 rhs) { return new int4x3(lhs ^ rhs.c0, lhs ^ rhs.c1, lhs ^ rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator ^(int4x3 lhs, int rhs) { return new int4x3(lhs.c0 ^ rhs, lhs.c1 ^ rhs, lhs.c2 ^ rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator ^(int4x3 lhs, int4x3 rhs) { return new int4x3(lhs.c0 ^ rhs.c0, lhs.c1 ^ rhs.c1, lhs.c2 ^ rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int4x3(bool v) => new int4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int4x3(double v) => new int4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int4x3(float v) => new int4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int4x3(uint v) => new int4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int4x3(bool4x3 v) => new int4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int4x3(double4x3 v) => new int4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int4x3(float4x3 v) => new int4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int4x3(uint4x3 v) => new int4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator >(int lhs, int4x3 rhs) { return new bool4x3(lhs > rhs.c0, lhs > rhs.c1, lhs > rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator >(int4x3 lhs, int rhs) { return new bool4x3(lhs.c0 > rhs, lhs.c1 > rhs, lhs.c2 > rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator >(int4x3 lhs, int4x3 rhs) { return new bool4x3(lhs.c0 > rhs.c0, lhs.c1 > rhs.c1, lhs.c2 > rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator >=(int lhs, int4x3 rhs) { return new bool4x3(lhs >= rhs.c0, lhs >= rhs.c1, lhs >= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator >=(int4x3 lhs, int rhs) { return new bool4x3(lhs.c0 >= rhs, lhs.c1 >= rhs, lhs.c2 >= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator >=(int4x3 lhs, int4x3 rhs) { return new bool4x3(lhs.c0 >= rhs.c0, lhs.c1 >= rhs.c1, lhs.c2 >= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator int4x3(int v) => new int4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator ++(int4x3 val) { return new int4x3(++val.c0, ++val.c1, ++val.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator !=(int lhs, int4x3 rhs) { return new bool4x3(lhs != rhs.c0, lhs != rhs.c1, lhs != rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator !=(int4x3 lhs, int rhs) { return new bool4x3(lhs.c0 != rhs, lhs.c1 != rhs, lhs.c2 != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator !=(int4x3 lhs, int4x3 rhs) { return new bool4x3(lhs.c0 != rhs.c0, lhs.c1 != rhs.c1, lhs.c2 != rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator <<(int4x3 x, int n) { return new int4x3(x.c0 << n, x.c1 << n, x.c2 << n); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator <(int lhs, int4x3 rhs) { return new bool4x3(lhs < rhs.c0, lhs < rhs.c1, lhs < rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator <(int4x3 lhs, int rhs) { return new bool4x3(lhs.c0 < rhs, lhs.c1 < rhs, lhs.c2 < rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator <(int4x3 lhs, int4x3 rhs) { return new bool4x3(lhs.c0 < rhs.c0, lhs.c1 < rhs.c1, lhs.c2 < rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator <=(int lhs, int4x3 rhs) { return new bool4x3(lhs <= rhs.c0, lhs <= rhs.c1, lhs <= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator <=(int4x3 lhs, int rhs) { return new bool4x3(lhs.c0 <= rhs, lhs.c1 <= rhs, lhs.c2 <= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator <=(int4x3 lhs, int4x3 rhs) { return new bool4x3(lhs.c0 <= rhs.c0, lhs.c1 <= rhs.c1, lhs.c2 <= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator %(int lhs, int4x3 rhs) { return new int4x3(lhs % rhs.c0, lhs % rhs.c1, lhs % rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator %(int4x3 lhs, int rhs) { return new int4x3(lhs.c0 % rhs, lhs.c1 % rhs, lhs.c2 % rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator %(int4x3 lhs, int4x3 rhs) { return new int4x3(lhs.c0 % rhs.c0, lhs.c1 % rhs.c1, lhs.c2 % rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator *(int lhs, int4x3 rhs) { return new int4x3(lhs * rhs.c0, lhs * rhs.c1, lhs * rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator *(int4x3 lhs, int rhs) { return new int4x3(lhs.c0 * rhs, lhs.c1 * rhs, lhs.c2 * rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator *(int4x3 lhs, int4x3 rhs) { return new int4x3(lhs.c0 * rhs.c0, lhs.c1 * rhs.c1, lhs.c2 * rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator ~(int4x3 val) { return new int4x3(~val.c0, ~val.c1, ~val.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator >>(int4x3 x, int n) { return new int4x3(x.c0 >> n, x.c1 >> n, x.c2 >> n); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator -(int lhs, int4x3 rhs) { return new int4x3(lhs - rhs.c0, lhs - rhs.c1, lhs - rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator -(int4x3 lhs, int rhs) { return new int4x3(lhs.c0 - rhs, lhs.c1 - rhs, lhs.c2 - rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator -(int4x3 lhs, int4x3 rhs) { return new int4x3(lhs.c0 - rhs.c0, lhs.c1 - rhs.c1, lhs.c2 - rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator -(int4x3 val) { return new int4x3(-val.c0, -val.c1, -val.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 operator +(int4x3 val) { return val; }

        public unsafe ref int4 this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 3) throw new ArgumentException("index must be between[0...2]");
#endif
                fixed (int4x3* array = &this) { return ref ((int4*)array)[index]; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(int4x3 rhs) => c0.Equals(rhs.c0) && c1.Equals(rhs.c1) && c2.Equals(rhs.c2);

        public override bool Equals(object o) => o is int4x3 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("int4x3({0}, {1}, {2},  {3}, {4}, {5},  {6}, {7}, {8},  {9}, {10}, {11})", c0.x, c1.x, c2.x, c0.y, c1.y, c2.y, c0.z, c1.z, c2.z, c0.w, c1.w, c2.w);
        public string ToString(string format, IFormatProvider formatProvider) => string.Format("int4x3({0}, {1}, {2},  {3}, {4}, {5},  {6}, {7}, {8},  {9}, {10}, {11})", c0.x.ToString(format, formatProvider), c1.x.ToString(format, formatProvider), c2.x.ToString(format, formatProvider), c0.y.ToString(format, formatProvider), c1.y.ToString(format, formatProvider), c2.y.ToString(format, formatProvider), c0.z.ToString(format, formatProvider), c1.z.ToString(format, formatProvider), c2.z.ToString(format, formatProvider), c0.w.ToString(format, formatProvider), c1.w.ToString(format, formatProvider), c2.w.ToString(format, formatProvider));
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 int4x3(bool v) => new int4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 int4x3(double v) => new int4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 int4x3(int v) => new int4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 int4x3(int m00, int m01, int m02, int m10, int m11, int m12, int m20, int m21, int m22, int m30, int m31, int m32) => new int4x3(m00, m01, m02, m10, m11, m12, m20, m21, m22, m30, m31, m32);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 int4x3(float v) => new int4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 int4x3(uint v) => new int4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 int4x3(bool4x3 v) => new int4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 int4x3(double4x3 v) => new int4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 int4x3(float4x3 v) => new int4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 int4x3(int4 c0, int4 c1, int4 c2) => new int4x3(c0, c1, c2);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4x3 int4x3(uint4x3 v) => new int4x3(v);
    }
}
