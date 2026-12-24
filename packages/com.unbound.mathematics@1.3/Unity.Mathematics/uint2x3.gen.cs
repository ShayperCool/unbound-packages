// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct uint2x3 : IEquatable<uint2x3>, IFormattable
    {
        public uint2 c0;
        public uint2 c1;
        public uint2 c2;
        public static readonly uint2x3 zero;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2x3(bool v)
        {
            this.c0 = new uint2(v);
            this.c1 = new uint2(v);
            this.c2 = new uint2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2x3(double v)
        {
            this.c0 = new uint2(v);
            this.c1 = new uint2(v);
            this.c2 = new uint2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2x3(int v)
        {
            this.c0 = new uint2(v);
            this.c1 = new uint2(v);
            this.c2 = new uint2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2x3(float v)
        {
            this.c0 = new uint2(v);
            this.c1 = new uint2(v);
            this.c2 = new uint2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2x3(uint v)
        {
            this.c0 = new uint2(v);
            this.c1 = new uint2(v);
            this.c2 = new uint2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2x3(uint m00, uint m01, uint m02, uint m10, uint m11, uint m12)
        {
            this.c0 = new uint2(m00, m10);
            this.c1 = new uint2(m01, m11);
            this.c2 = new uint2(m02, m12);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2x3(bool2x3 v)
        {
            this.c0 = new uint2(v.c0);
            this.c1 = new uint2(v.c1);
            this.c2 = new uint2(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2x3(double2x3 v)
        {
            this.c0 = new uint2(v.c0);
            this.c1 = new uint2(v.c1);
            this.c2 = new uint2(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2x3(float2x3 v)
        {
            this.c0 = new uint2(v.c0);
            this.c1 = new uint2(v.c1);
            this.c2 = new uint2(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2x3(int2x3 v)
        {
            this.c0 = new uint2(v.c0);
            this.c1 = new uint2(v.c1);
            this.c2 = new uint2(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2x3(uint2 c0, uint2 c1, uint2 c2)
        {
            this.c0 = c0;
            this.c1 = c1;
            this.c2 = c2;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator +(uint lhs, uint2x3 rhs) { return new uint2x3(lhs + rhs.c0, lhs + rhs.c1, lhs + rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator +(uint2x3 lhs, uint rhs) { return new uint2x3(lhs.c0 + rhs, lhs.c1 + rhs, lhs.c2 + rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator +(uint2x3 lhs, uint2x3 rhs) { return new uint2x3(lhs.c0 + rhs.c0, lhs.c1 + rhs.c1, lhs.c2 + rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator &(uint lhs, uint2x3 rhs) { return new uint2x3(lhs & rhs.c0, lhs & rhs.c1, lhs & rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator &(uint2x3 lhs, uint rhs) { return new uint2x3(lhs.c0 & rhs, lhs.c1 & rhs, lhs.c2 & rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator &(uint2x3 lhs, uint2x3 rhs) { return new uint2x3(lhs.c0 & rhs.c0, lhs.c1 & rhs.c1, lhs.c2 & rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator |(uint lhs, uint2x3 rhs) { return new uint2x3(lhs | rhs.c0, lhs | rhs.c1, lhs | rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator |(uint2x3 lhs, uint rhs) { return new uint2x3(lhs.c0 | rhs, lhs.c1 | rhs, lhs.c2 | rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator |(uint2x3 lhs, uint2x3 rhs) { return new uint2x3(lhs.c0 | rhs.c0, lhs.c1 | rhs.c1, lhs.c2 | rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator --(uint2x3 val) { return new uint2x3(--val.c0, --val.c1, --val.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator /(uint lhs, uint2x3 rhs) { return new uint2x3(lhs / rhs.c0, lhs / rhs.c1, lhs / rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator /(uint2x3 lhs, uint rhs) { return new uint2x3(lhs.c0 / rhs, lhs.c1 / rhs, lhs.c2 / rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator /(uint2x3 lhs, uint2x3 rhs) { return new uint2x3(lhs.c0 / rhs.c0, lhs.c1 / rhs.c1, lhs.c2 / rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x3 operator ==(uint lhs, uint2x3 rhs) { return new bool2x3(lhs == rhs.c0, lhs == rhs.c1, lhs == rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x3 operator ==(uint2x3 lhs, uint rhs) { return new bool2x3(lhs.c0 == rhs, lhs.c1 == rhs, lhs.c2 == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x3 operator ==(uint2x3 lhs, uint2x3 rhs) { return new bool2x3(lhs.c0 == rhs.c0, lhs.c1 == rhs.c1, lhs.c2 == rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator ^(uint lhs, uint2x3 rhs) { return new uint2x3(lhs ^ rhs.c0, lhs ^ rhs.c1, lhs ^ rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator ^(uint2x3 lhs, uint rhs) { return new uint2x3(lhs.c0 ^ rhs, lhs.c1 ^ rhs, lhs.c2 ^ rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator ^(uint2x3 lhs, uint2x3 rhs) { return new uint2x3(lhs.c0 ^ rhs.c0, lhs.c1 ^ rhs.c1, lhs.c2 ^ rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint2x3(bool v) => new uint2x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint2x3(double v) => new uint2x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint2x3(int v) => new uint2x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint2x3(float v) => new uint2x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint2x3(bool2x3 v) => new uint2x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint2x3(double2x3 v) => new uint2x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint2x3(float2x3 v) => new uint2x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint2x3(int2x3 v) => new uint2x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x3 operator >(uint lhs, uint2x3 rhs) { return new bool2x3(lhs > rhs.c0, lhs > rhs.c1, lhs > rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x3 operator >(uint2x3 lhs, uint rhs) { return new bool2x3(lhs.c0 > rhs, lhs.c1 > rhs, lhs.c2 > rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x3 operator >(uint2x3 lhs, uint2x3 rhs) { return new bool2x3(lhs.c0 > rhs.c0, lhs.c1 > rhs.c1, lhs.c2 > rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x3 operator >=(uint lhs, uint2x3 rhs) { return new bool2x3(lhs >= rhs.c0, lhs >= rhs.c1, lhs >= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x3 operator >=(uint2x3 lhs, uint rhs) { return new bool2x3(lhs.c0 >= rhs, lhs.c1 >= rhs, lhs.c2 >= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x3 operator >=(uint2x3 lhs, uint2x3 rhs) { return new bool2x3(lhs.c0 >= rhs.c0, lhs.c1 >= rhs.c1, lhs.c2 >= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator uint2x3(uint v) => new uint2x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator ++(uint2x3 val) { return new uint2x3(++val.c0, ++val.c1, ++val.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x3 operator !=(uint lhs, uint2x3 rhs) { return new bool2x3(lhs != rhs.c0, lhs != rhs.c1, lhs != rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x3 operator !=(uint2x3 lhs, uint rhs) { return new bool2x3(lhs.c0 != rhs, lhs.c1 != rhs, lhs.c2 != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x3 operator !=(uint2x3 lhs, uint2x3 rhs) { return new bool2x3(lhs.c0 != rhs.c0, lhs.c1 != rhs.c1, lhs.c2 != rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator <<(uint2x3 x, int n) { return new uint2x3(x.c0 << n, x.c1 << n, x.c2 << n); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x3 operator <(uint lhs, uint2x3 rhs) { return new bool2x3(lhs < rhs.c0, lhs < rhs.c1, lhs < rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x3 operator <(uint2x3 lhs, uint rhs) { return new bool2x3(lhs.c0 < rhs, lhs.c1 < rhs, lhs.c2 < rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x3 operator <(uint2x3 lhs, uint2x3 rhs) { return new bool2x3(lhs.c0 < rhs.c0, lhs.c1 < rhs.c1, lhs.c2 < rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x3 operator <=(uint lhs, uint2x3 rhs) { return new bool2x3(lhs <= rhs.c0, lhs <= rhs.c1, lhs <= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x3 operator <=(uint2x3 lhs, uint rhs) { return new bool2x3(lhs.c0 <= rhs, lhs.c1 <= rhs, lhs.c2 <= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x3 operator <=(uint2x3 lhs, uint2x3 rhs) { return new bool2x3(lhs.c0 <= rhs.c0, lhs.c1 <= rhs.c1, lhs.c2 <= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator %(uint lhs, uint2x3 rhs) { return new uint2x3(lhs % rhs.c0, lhs % rhs.c1, lhs % rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator %(uint2x3 lhs, uint rhs) { return new uint2x3(lhs.c0 % rhs, lhs.c1 % rhs, lhs.c2 % rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator %(uint2x3 lhs, uint2x3 rhs) { return new uint2x3(lhs.c0 % rhs.c0, lhs.c1 % rhs.c1, lhs.c2 % rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator *(uint lhs, uint2x3 rhs) { return new uint2x3(lhs * rhs.c0, lhs * rhs.c1, lhs * rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator *(uint2x3 lhs, uint rhs) { return new uint2x3(lhs.c0 * rhs, lhs.c1 * rhs, lhs.c2 * rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator *(uint2x3 lhs, uint2x3 rhs) { return new uint2x3(lhs.c0 * rhs.c0, lhs.c1 * rhs.c1, lhs.c2 * rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator ~(uint2x3 val) { return new uint2x3(~val.c0, ~val.c1, ~val.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator >>(uint2x3 x, int n) { return new uint2x3(x.c0 >> n, x.c1 >> n, x.c2 >> n); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator -(uint lhs, uint2x3 rhs) { return new uint2x3(lhs - rhs.c0, lhs - rhs.c1, lhs - rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator -(uint2x3 lhs, uint rhs) { return new uint2x3(lhs.c0 - rhs, lhs.c1 - rhs, lhs.c2 - rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator -(uint2x3 lhs, uint2x3 rhs) { return new uint2x3(lhs.c0 - rhs.c0, lhs.c1 - rhs.c1, lhs.c2 - rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator -(uint2x3 val) { return new uint2x3(-val.c0, -val.c1, -val.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 operator +(uint2x3 val) { return new uint2x3(+val.c0, +val.c1, +val.c2); }

        public unsafe ref uint2 this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 3) throw new ArgumentException("index must be between[0...2]");
#endif
                fixed (uint2x3* array = &this) { return ref ((uint2*)array)[index]; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(uint2x3 rhs) => c0.Equals(rhs.c0) && c1.Equals(rhs.c1) && c2.Equals(rhs.c2);

        public override bool Equals(object o) => o is uint2x3 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("uint2x3({0}, {1}, {2},  {3}, {4}, {5})", c0.x, c1.x, c2.x, c0.y, c1.y, c2.y);
        public string ToString(string format, IFormatProvider formatProvider) => string.Format("uint2x3({0}, {1}, {2},  {3}, {4}, {5})", c0.x.ToString(format, formatProvider), c1.x.ToString(format, formatProvider), c2.x.ToString(format, formatProvider), c0.y.ToString(format, formatProvider), c1.y.ToString(format, formatProvider), c2.y.ToString(format, formatProvider));
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 uint2x3(bool v) => new uint2x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 uint2x3(double v) => new uint2x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 uint2x3(int v) => new uint2x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 uint2x3(float v) => new uint2x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 uint2x3(uint v) => new uint2x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 uint2x3(uint m00, uint m01, uint m02, uint m10, uint m11, uint m12) => new uint2x3(m00, m01, m02, m10, m11, m12);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 uint2x3(bool2x3 v) => new uint2x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 uint2x3(double2x3 v) => new uint2x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 uint2x3(float2x3 v) => new uint2x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 uint2x3(int2x3 v) => new uint2x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2x3 uint2x3(uint2 c0, uint2 c1, uint2 c2) => new uint2x3(c0, c1, c2);
    }
}
