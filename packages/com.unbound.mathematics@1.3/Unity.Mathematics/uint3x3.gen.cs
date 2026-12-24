// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct uint3x3 : IEquatable<uint3x3>, IFormattable
    {
        public uint3 c0;
        public uint3 c1;
        public uint3 c2;
        public static readonly uint3x3 identity = new uint3x3(new uint3(1u, 0u, 0u), new uint3(0u, 1u, 0u), new uint3(0u, 0u, 1u));
        public static readonly uint3x3 zero;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x3(bool v)
        {
            this.c0 = new uint3(v);
            this.c1 = new uint3(v);
            this.c2 = new uint3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x3(double v)
        {
            this.c0 = new uint3(v);
            this.c1 = new uint3(v);
            this.c2 = new uint3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x3(int v)
        {
            this.c0 = new uint3(v);
            this.c1 = new uint3(v);
            this.c2 = new uint3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x3(float v)
        {
            this.c0 = new uint3(v);
            this.c1 = new uint3(v);
            this.c2 = new uint3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x3(uint v)
        {
            this.c0 = new uint3(v);
            this.c1 = new uint3(v);
            this.c2 = new uint3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x3(uint m00, uint m01, uint m02, uint m10, uint m11, uint m12, uint m20, uint m21, uint m22)
        {
            this.c0 = new uint3(m00, m10, m20);
            this.c1 = new uint3(m01, m11, m21);
            this.c2 = new uint3(m02, m12, m22);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x3(bool3x3 v)
        {
            this.c0 = new uint3(v.c0);
            this.c1 = new uint3(v.c1);
            this.c2 = new uint3(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x3(double3x3 v)
        {
            this.c0 = new uint3(v.c0);
            this.c1 = new uint3(v.c1);
            this.c2 = new uint3(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x3(float3x3 v)
        {
            this.c0 = new uint3(v.c0);
            this.c1 = new uint3(v.c1);
            this.c2 = new uint3(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x3(int3x3 v)
        {
            this.c0 = new uint3(v.c0);
            this.c1 = new uint3(v.c1);
            this.c2 = new uint3(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x3(uint3 c0, uint3 c1, uint3 c2)
        {
            this.c0 = c0;
            this.c1 = c1;
            this.c2 = c2;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator +(uint lhs, uint3x3 rhs) { return new uint3x3(lhs + rhs.c0, lhs + rhs.c1, lhs + rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator +(uint3x3 lhs, uint rhs) { return new uint3x3(lhs.c0 + rhs, lhs.c1 + rhs, lhs.c2 + rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator +(uint3x3 lhs, uint3x3 rhs) { return new uint3x3(lhs.c0 + rhs.c0, lhs.c1 + rhs.c1, lhs.c2 + rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator &(uint lhs, uint3x3 rhs) { return new uint3x3(lhs & rhs.c0, lhs & rhs.c1, lhs & rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator &(uint3x3 lhs, uint rhs) { return new uint3x3(lhs.c0 & rhs, lhs.c1 & rhs, lhs.c2 & rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator &(uint3x3 lhs, uint3x3 rhs) { return new uint3x3(lhs.c0 & rhs.c0, lhs.c1 & rhs.c1, lhs.c2 & rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator |(uint lhs, uint3x3 rhs) { return new uint3x3(lhs | rhs.c0, lhs | rhs.c1, lhs | rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator |(uint3x3 lhs, uint rhs) { return new uint3x3(lhs.c0 | rhs, lhs.c1 | rhs, lhs.c2 | rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator |(uint3x3 lhs, uint3x3 rhs) { return new uint3x3(lhs.c0 | rhs.c0, lhs.c1 | rhs.c1, lhs.c2 | rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator --(uint3x3 val) { return new uint3x3(--val.c0, --val.c1, --val.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator /(uint lhs, uint3x3 rhs) { return new uint3x3(lhs / rhs.c0, lhs / rhs.c1, lhs / rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator /(uint3x3 lhs, uint rhs) { return new uint3x3(lhs.c0 / rhs, lhs.c1 / rhs, lhs.c2 / rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator /(uint3x3 lhs, uint3x3 rhs) { return new uint3x3(lhs.c0 / rhs.c0, lhs.c1 / rhs.c1, lhs.c2 / rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator ==(uint lhs, uint3x3 rhs) { return new bool3x3(lhs == rhs.c0, lhs == rhs.c1, lhs == rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator ==(uint3x3 lhs, uint rhs) { return new bool3x3(lhs.c0 == rhs, lhs.c1 == rhs, lhs.c2 == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator ==(uint3x3 lhs, uint3x3 rhs) { return new bool3x3(lhs.c0 == rhs.c0, lhs.c1 == rhs.c1, lhs.c2 == rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator ^(uint lhs, uint3x3 rhs) { return new uint3x3(lhs ^ rhs.c0, lhs ^ rhs.c1, lhs ^ rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator ^(uint3x3 lhs, uint rhs) { return new uint3x3(lhs.c0 ^ rhs, lhs.c1 ^ rhs, lhs.c2 ^ rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator ^(uint3x3 lhs, uint3x3 rhs) { return new uint3x3(lhs.c0 ^ rhs.c0, lhs.c1 ^ rhs.c1, lhs.c2 ^ rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint3x3(bool v) => new uint3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint3x3(double v) => new uint3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint3x3(int v) => new uint3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint3x3(float v) => new uint3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint3x3(bool3x3 v) => new uint3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint3x3(double3x3 v) => new uint3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint3x3(float3x3 v) => new uint3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint3x3(int3x3 v) => new uint3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator >(uint lhs, uint3x3 rhs) { return new bool3x3(lhs > rhs.c0, lhs > rhs.c1, lhs > rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator >(uint3x3 lhs, uint rhs) { return new bool3x3(lhs.c0 > rhs, lhs.c1 > rhs, lhs.c2 > rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator >(uint3x3 lhs, uint3x3 rhs) { return new bool3x3(lhs.c0 > rhs.c0, lhs.c1 > rhs.c1, lhs.c2 > rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator >=(uint lhs, uint3x3 rhs) { return new bool3x3(lhs >= rhs.c0, lhs >= rhs.c1, lhs >= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator >=(uint3x3 lhs, uint rhs) { return new bool3x3(lhs.c0 >= rhs, lhs.c1 >= rhs, lhs.c2 >= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator >=(uint3x3 lhs, uint3x3 rhs) { return new bool3x3(lhs.c0 >= rhs.c0, lhs.c1 >= rhs.c1, lhs.c2 >= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator uint3x3(uint v) => new uint3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator ++(uint3x3 val) { return new uint3x3(++val.c0, ++val.c1, ++val.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator !=(uint lhs, uint3x3 rhs) { return new bool3x3(lhs != rhs.c0, lhs != rhs.c1, lhs != rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator !=(uint3x3 lhs, uint rhs) { return new bool3x3(lhs.c0 != rhs, lhs.c1 != rhs, lhs.c2 != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator !=(uint3x3 lhs, uint3x3 rhs) { return new bool3x3(lhs.c0 != rhs.c0, lhs.c1 != rhs.c1, lhs.c2 != rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator <<(uint3x3 x, int n) { return new uint3x3(x.c0 << n, x.c1 << n, x.c2 << n); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator <(uint lhs, uint3x3 rhs) { return new bool3x3(lhs < rhs.c0, lhs < rhs.c1, lhs < rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator <(uint3x3 lhs, uint rhs) { return new bool3x3(lhs.c0 < rhs, lhs.c1 < rhs, lhs.c2 < rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator <(uint3x3 lhs, uint3x3 rhs) { return new bool3x3(lhs.c0 < rhs.c0, lhs.c1 < rhs.c1, lhs.c2 < rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator <=(uint lhs, uint3x3 rhs) { return new bool3x3(lhs <= rhs.c0, lhs <= rhs.c1, lhs <= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator <=(uint3x3 lhs, uint rhs) { return new bool3x3(lhs.c0 <= rhs, lhs.c1 <= rhs, lhs.c2 <= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator <=(uint3x3 lhs, uint3x3 rhs) { return new bool3x3(lhs.c0 <= rhs.c0, lhs.c1 <= rhs.c1, lhs.c2 <= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator %(uint lhs, uint3x3 rhs) { return new uint3x3(lhs % rhs.c0, lhs % rhs.c1, lhs % rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator %(uint3x3 lhs, uint rhs) { return new uint3x3(lhs.c0 % rhs, lhs.c1 % rhs, lhs.c2 % rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator %(uint3x3 lhs, uint3x3 rhs) { return new uint3x3(lhs.c0 % rhs.c0, lhs.c1 % rhs.c1, lhs.c2 % rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator *(uint lhs, uint3x3 rhs) { return new uint3x3(lhs * rhs.c0, lhs * rhs.c1, lhs * rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator *(uint3x3 lhs, uint rhs) { return new uint3x3(lhs.c0 * rhs, lhs.c1 * rhs, lhs.c2 * rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator *(uint3x3 lhs, uint3x3 rhs) { return new uint3x3(lhs.c0 * rhs.c0, lhs.c1 * rhs.c1, lhs.c2 * rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator ~(uint3x3 val) { return new uint3x3(~val.c0, ~val.c1, ~val.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator >>(uint3x3 x, int n) { return new uint3x3(x.c0 >> n, x.c1 >> n, x.c2 >> n); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator -(uint lhs, uint3x3 rhs) { return new uint3x3(lhs - rhs.c0, lhs - rhs.c1, lhs - rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator -(uint3x3 lhs, uint rhs) { return new uint3x3(lhs.c0 - rhs, lhs.c1 - rhs, lhs.c2 - rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator -(uint3x3 lhs, uint3x3 rhs) { return new uint3x3(lhs.c0 - rhs.c0, lhs.c1 - rhs.c1, lhs.c2 - rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator -(uint3x3 val) { return new uint3x3(-val.c0, -val.c1, -val.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 operator +(uint3x3 val) { return new uint3x3(+val.c0, +val.c1, +val.c2); }

        public unsafe ref uint3 this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 3) throw new ArgumentException("index must be between[0...2]");
#endif
                fixed (uint3x3* array = &this) { return ref ((uint3*)array)[index]; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(uint3x3 rhs) => c0.Equals(rhs.c0) && c1.Equals(rhs.c1) && c2.Equals(rhs.c2);

        public override bool Equals(object o) => o is uint3x3 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("uint3x3({0}, {1}, {2},  {3}, {4}, {5},  {6}, {7}, {8})", c0.x, c1.x, c2.x, c0.y, c1.y, c2.y, c0.z, c1.z, c2.z);
        public string ToString(string format, IFormatProvider formatProvider) => string.Format("uint3x3({0}, {1}, {2},  {3}, {4}, {5},  {6}, {7}, {8})", c0.x.ToString(format, formatProvider), c1.x.ToString(format, formatProvider), c2.x.ToString(format, formatProvider), c0.y.ToString(format, formatProvider), c1.y.ToString(format, formatProvider), c2.y.ToString(format, formatProvider), c0.z.ToString(format, formatProvider), c1.z.ToString(format, formatProvider), c2.z.ToString(format, formatProvider));
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 uint3x3(bool v) => new uint3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 uint3x3(double v) => new uint3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 uint3x3(int v) => new uint3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 uint3x3(float v) => new uint3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 uint3x3(uint v) => new uint3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 uint3x3(uint m00, uint m01, uint m02, uint m10, uint m11, uint m12, uint m20, uint m21, uint m22) => new uint3x3(m00, m01, m02, m10, m11, m12, m20, m21, m22);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 uint3x3(bool3x3 v) => new uint3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 uint3x3(double3x3 v) => new uint3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 uint3x3(float3x3 v) => new uint3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 uint3x3(int3x3 v) => new uint3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x3 uint3x3(uint3 c0, uint3 c1, uint3 c2) => new uint3x3(c0, c1, c2);
    }
}
