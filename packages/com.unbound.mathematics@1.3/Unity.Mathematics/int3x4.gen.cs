// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct int3x4 : IEquatable<int3x4>, IFormattable
    {
        public int3 c0;
        public int3 c1;
        public int3 c2;
        public int3 c3;
        public static readonly int3x4 zero;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int3x4(bool v)
        {
            this.c0 = new int3(v);
            this.c1 = new int3(v);
            this.c2 = new int3(v);
            this.c3 = new int3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int3x4(double v)
        {
            this.c0 = new int3(v);
            this.c1 = new int3(v);
            this.c2 = new int3(v);
            this.c3 = new int3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int3x4(int v)
        {
            this.c0 = new int3(v);
            this.c1 = new int3(v);
            this.c2 = new int3(v);
            this.c3 = new int3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int3x4(int m00, int m01, int m02, int m03, int m10, int m11, int m12, int m13, int m20, int m21, int m22, int m23)
        {
            this.c0 = new int3(m00, m10, m20);
            this.c1 = new int3(m01, m11, m21);
            this.c2 = new int3(m02, m12, m22);
            this.c3 = new int3(m03, m13, m23);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int3x4(float v)
        {
            this.c0 = new int3(v);
            this.c1 = new int3(v);
            this.c2 = new int3(v);
            this.c3 = new int3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int3x4(uint v)
        {
            this.c0 = new int3(v);
            this.c1 = new int3(v);
            this.c2 = new int3(v);
            this.c3 = new int3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int3x4(bool3x4 v)
        {
            this.c0 = new int3(v.c0);
            this.c1 = new int3(v.c1);
            this.c2 = new int3(v.c2);
            this.c3 = new int3(v.c3);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int3x4(double3x4 v)
        {
            this.c0 = new int3(v.c0);
            this.c1 = new int3(v.c1);
            this.c2 = new int3(v.c2);
            this.c3 = new int3(v.c3);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int3x4(float3x4 v)
        {
            this.c0 = new int3(v.c0);
            this.c1 = new int3(v.c1);
            this.c2 = new int3(v.c2);
            this.c3 = new int3(v.c3);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int3x4(int3 c0, int3 c1, int3 c2, int3 c3)
        {
            this.c0 = c0;
            this.c1 = c1;
            this.c2 = c2;
            this.c3 = c3;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int3x4(uint3x4 v)
        {
            this.c0 = new int3(v.c0);
            this.c1 = new int3(v.c1);
            this.c2 = new int3(v.c2);
            this.c3 = new int3(v.c3);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator +(int lhs, int3x4 rhs) { return new int3x4(lhs + rhs.c0, lhs + rhs.c1, lhs + rhs.c2, lhs + rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator +(int3x4 lhs, int rhs) { return new int3x4(lhs.c0 + rhs, lhs.c1 + rhs, lhs.c2 + rhs, lhs.c3 + rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator +(int3x4 lhs, int3x4 rhs) { return new int3x4(lhs.c0 + rhs.c0, lhs.c1 + rhs.c1, lhs.c2 + rhs.c2, lhs.c3 + rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator &(int lhs, int3x4 rhs) { return new int3x4(lhs & rhs.c0, lhs & rhs.c1, lhs & rhs.c2, lhs & rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator &(int3x4 lhs, int rhs) { return new int3x4(lhs.c0 & rhs, lhs.c1 & rhs, lhs.c2 & rhs, lhs.c3 & rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator &(int3x4 lhs, int3x4 rhs) { return new int3x4(lhs.c0 & rhs.c0, lhs.c1 & rhs.c1, lhs.c2 & rhs.c2, lhs.c3 & rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator |(int lhs, int3x4 rhs) { return new int3x4(lhs | rhs.c0, lhs | rhs.c1, lhs | rhs.c2, lhs | rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator |(int3x4 lhs, int rhs) { return new int3x4(lhs.c0 | rhs, lhs.c1 | rhs, lhs.c2 | rhs, lhs.c3 | rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator |(int3x4 lhs, int3x4 rhs) { return new int3x4(lhs.c0 | rhs.c0, lhs.c1 | rhs.c1, lhs.c2 | rhs.c2, lhs.c3 | rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator --(int3x4 val) { return new int3x4(--val.c0, --val.c1, --val.c2, --val.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator /(int lhs, int3x4 rhs) { return new int3x4(lhs / rhs.c0, lhs / rhs.c1, lhs / rhs.c2, lhs / rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator /(int3x4 lhs, int rhs) { return new int3x4(lhs.c0 / rhs, lhs.c1 / rhs, lhs.c2 / rhs, lhs.c3 / rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator /(int3x4 lhs, int3x4 rhs) { return new int3x4(lhs.c0 / rhs.c0, lhs.c1 / rhs.c1, lhs.c2 / rhs.c2, lhs.c3 / rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x4 operator ==(int lhs, int3x4 rhs) { return new bool3x4(lhs == rhs.c0, lhs == rhs.c1, lhs == rhs.c2, lhs == rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x4 operator ==(int3x4 lhs, int rhs) { return new bool3x4(lhs.c0 == rhs, lhs.c1 == rhs, lhs.c2 == rhs, lhs.c3 == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x4 operator ==(int3x4 lhs, int3x4 rhs) { return new bool3x4(lhs.c0 == rhs.c0, lhs.c1 == rhs.c1, lhs.c2 == rhs.c2, lhs.c3 == rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator ^(int lhs, int3x4 rhs) { return new int3x4(lhs ^ rhs.c0, lhs ^ rhs.c1, lhs ^ rhs.c2, lhs ^ rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator ^(int3x4 lhs, int rhs) { return new int3x4(lhs.c0 ^ rhs, lhs.c1 ^ rhs, lhs.c2 ^ rhs, lhs.c3 ^ rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator ^(int3x4 lhs, int3x4 rhs) { return new int3x4(lhs.c0 ^ rhs.c0, lhs.c1 ^ rhs.c1, lhs.c2 ^ rhs.c2, lhs.c3 ^ rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int3x4(bool v) => new int3x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int3x4(double v) => new int3x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int3x4(float v) => new int3x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int3x4(uint v) => new int3x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int3x4(bool3x4 v) => new int3x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int3x4(double3x4 v) => new int3x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int3x4(float3x4 v) => new int3x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int3x4(uint3x4 v) => new int3x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x4 operator >(int lhs, int3x4 rhs) { return new bool3x4(lhs > rhs.c0, lhs > rhs.c1, lhs > rhs.c2, lhs > rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x4 operator >(int3x4 lhs, int rhs) { return new bool3x4(lhs.c0 > rhs, lhs.c1 > rhs, lhs.c2 > rhs, lhs.c3 > rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x4 operator >(int3x4 lhs, int3x4 rhs) { return new bool3x4(lhs.c0 > rhs.c0, lhs.c1 > rhs.c1, lhs.c2 > rhs.c2, lhs.c3 > rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x4 operator >=(int lhs, int3x4 rhs) { return new bool3x4(lhs >= rhs.c0, lhs >= rhs.c1, lhs >= rhs.c2, lhs >= rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x4 operator >=(int3x4 lhs, int rhs) { return new bool3x4(lhs.c0 >= rhs, lhs.c1 >= rhs, lhs.c2 >= rhs, lhs.c3 >= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x4 operator >=(int3x4 lhs, int3x4 rhs) { return new bool3x4(lhs.c0 >= rhs.c0, lhs.c1 >= rhs.c1, lhs.c2 >= rhs.c2, lhs.c3 >= rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator int3x4(int v) => new int3x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator ++(int3x4 val) { return new int3x4(++val.c0, ++val.c1, ++val.c2, ++val.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x4 operator !=(int lhs, int3x4 rhs) { return new bool3x4(lhs != rhs.c0, lhs != rhs.c1, lhs != rhs.c2, lhs != rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x4 operator !=(int3x4 lhs, int rhs) { return new bool3x4(lhs.c0 != rhs, lhs.c1 != rhs, lhs.c2 != rhs, lhs.c3 != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x4 operator !=(int3x4 lhs, int3x4 rhs) { return new bool3x4(lhs.c0 != rhs.c0, lhs.c1 != rhs.c1, lhs.c2 != rhs.c2, lhs.c3 != rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator <<(int3x4 x, int n) { return new int3x4(x.c0 << n, x.c1 << n, x.c2 << n, x.c3 << n); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x4 operator <(int lhs, int3x4 rhs) { return new bool3x4(lhs < rhs.c0, lhs < rhs.c1, lhs < rhs.c2, lhs < rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x4 operator <(int3x4 lhs, int rhs) { return new bool3x4(lhs.c0 < rhs, lhs.c1 < rhs, lhs.c2 < rhs, lhs.c3 < rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x4 operator <(int3x4 lhs, int3x4 rhs) { return new bool3x4(lhs.c0 < rhs.c0, lhs.c1 < rhs.c1, lhs.c2 < rhs.c2, lhs.c3 < rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x4 operator <=(int lhs, int3x4 rhs) { return new bool3x4(lhs <= rhs.c0, lhs <= rhs.c1, lhs <= rhs.c2, lhs <= rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x4 operator <=(int3x4 lhs, int rhs) { return new bool3x4(lhs.c0 <= rhs, lhs.c1 <= rhs, lhs.c2 <= rhs, lhs.c3 <= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x4 operator <=(int3x4 lhs, int3x4 rhs) { return new bool3x4(lhs.c0 <= rhs.c0, lhs.c1 <= rhs.c1, lhs.c2 <= rhs.c2, lhs.c3 <= rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator %(int lhs, int3x4 rhs) { return new int3x4(lhs % rhs.c0, lhs % rhs.c1, lhs % rhs.c2, lhs % rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator %(int3x4 lhs, int rhs) { return new int3x4(lhs.c0 % rhs, lhs.c1 % rhs, lhs.c2 % rhs, lhs.c3 % rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator %(int3x4 lhs, int3x4 rhs) { return new int3x4(lhs.c0 % rhs.c0, lhs.c1 % rhs.c1, lhs.c2 % rhs.c2, lhs.c3 % rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator *(int lhs, int3x4 rhs) { return new int3x4(lhs * rhs.c0, lhs * rhs.c1, lhs * rhs.c2, lhs * rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator *(int3x4 lhs, int rhs) { return new int3x4(lhs.c0 * rhs, lhs.c1 * rhs, lhs.c2 * rhs, lhs.c3 * rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator *(int3x4 lhs, int3x4 rhs) { return new int3x4(lhs.c0 * rhs.c0, lhs.c1 * rhs.c1, lhs.c2 * rhs.c2, lhs.c3 * rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator ~(int3x4 val) { return new int3x4(~val.c0, ~val.c1, ~val.c2, ~val.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator >>(int3x4 x, int n) { return new int3x4(x.c0 >> n, x.c1 >> n, x.c2 >> n, x.c3 >> n); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator -(int lhs, int3x4 rhs) { return new int3x4(lhs - rhs.c0, lhs - rhs.c1, lhs - rhs.c2, lhs - rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator -(int3x4 lhs, int rhs) { return new int3x4(lhs.c0 - rhs, lhs.c1 - rhs, lhs.c2 - rhs, lhs.c3 - rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator -(int3x4 lhs, int3x4 rhs) { return new int3x4(lhs.c0 - rhs.c0, lhs.c1 - rhs.c1, lhs.c2 - rhs.c2, lhs.c3 - rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator -(int3x4 val) { return new int3x4(-val.c0, -val.c1, -val.c2, -val.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 operator +(int3x4 val) { return val; }

        public unsafe ref int3 this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 4) throw new ArgumentException("index must be between[0...3]");
#endif
                fixed (int3x4* array = &this) { return ref ((int3*)array)[index]; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(int3x4 rhs) => c0.Equals(rhs.c0) && c1.Equals(rhs.c1) && c2.Equals(rhs.c2) && c3.Equals(rhs.c3);

        public override bool Equals(object o) => o is int3x4 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("int3x4({0}, {1}, {2}, {3},  {4}, {5}, {6}, {7},  {8}, {9}, {10}, {11})", c0.x, c1.x, c2.x, c3.x, c0.y, c1.y, c2.y, c3.y, c0.z, c1.z, c2.z, c3.z);
        public string ToString(string format, IFormatProvider formatProvider) => string.Format("int3x4({0}, {1}, {2}, {3},  {4}, {5}, {6}, {7},  {8}, {9}, {10}, {11})", c0.x.ToString(format, formatProvider), c1.x.ToString(format, formatProvider), c2.x.ToString(format, formatProvider), c3.x.ToString(format, formatProvider), c0.y.ToString(format, formatProvider), c1.y.ToString(format, formatProvider), c2.y.ToString(format, formatProvider), c3.y.ToString(format, formatProvider), c0.z.ToString(format, formatProvider), c1.z.ToString(format, formatProvider), c2.z.ToString(format, formatProvider), c3.z.ToString(format, formatProvider));
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 int3x4(bool v) => new int3x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 int3x4(double v) => new int3x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 int3x4(int v) => new int3x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 int3x4(int m00, int m01, int m02, int m03, int m10, int m11, int m12, int m13, int m20, int m21, int m22, int m23) => new int3x4(m00, m01, m02, m03, m10, m11, m12, m13, m20, m21, m22, m23);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 int3x4(float v) => new int3x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 int3x4(uint v) => new int3x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 int3x4(bool3x4 v) => new int3x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 int3x4(double3x4 v) => new int3x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 int3x4(float3x4 v) => new int3x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 int3x4(int3 c0, int3 c1, int3 c2, int3 c3) => new int3x4(c0, c1, c2, c3);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3x4 int3x4(uint3x4 v) => new int3x4(v);
    }
}
