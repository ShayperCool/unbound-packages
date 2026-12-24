// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct uint3x2 : IEquatable<uint3x2>, IFormattable
    {
        public uint3 c0;
        public uint3 c1;
        public static readonly uint3x2 zero;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x2(bool v)
        {
            this.c0 = new uint3(v);
            this.c1 = new uint3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x2(double v)
        {
            this.c0 = new uint3(v);
            this.c1 = new uint3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x2(int v)
        {
            this.c0 = new uint3(v);
            this.c1 = new uint3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x2(float v)
        {
            this.c0 = new uint3(v);
            this.c1 = new uint3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x2(uint v)
        {
            this.c0 = new uint3(v);
            this.c1 = new uint3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x2(uint m00, uint m01, uint m10, uint m11, uint m20, uint m21)
        {
            this.c0 = new uint3(m00, m10, m20);
            this.c1 = new uint3(m01, m11, m21);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x2(bool3x2 v)
        {
            this.c0 = new uint3(v.c0);
            this.c1 = new uint3(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x2(double3x2 v)
        {
            this.c0 = new uint3(v.c0);
            this.c1 = new uint3(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x2(float3x2 v)
        {
            this.c0 = new uint3(v.c0);
            this.c1 = new uint3(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x2(int3x2 v)
        {
            this.c0 = new uint3(v.c0);
            this.c1 = new uint3(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3x2(uint3 c0, uint3 c1)
        {
            this.c0 = c0;
            this.c1 = c1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator +(uint lhs, uint3x2 rhs) { return new uint3x2(lhs + rhs.c0, lhs + rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator +(uint3x2 lhs, uint rhs) { return new uint3x2(lhs.c0 + rhs, lhs.c1 + rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator +(uint3x2 lhs, uint3x2 rhs) { return new uint3x2(lhs.c0 + rhs.c0, lhs.c1 + rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator &(uint lhs, uint3x2 rhs) { return new uint3x2(lhs & rhs.c0, lhs & rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator &(uint3x2 lhs, uint rhs) { return new uint3x2(lhs.c0 & rhs, lhs.c1 & rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator &(uint3x2 lhs, uint3x2 rhs) { return new uint3x2(lhs.c0 & rhs.c0, lhs.c1 & rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator |(uint lhs, uint3x2 rhs) { return new uint3x2(lhs | rhs.c0, lhs | rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator |(uint3x2 lhs, uint rhs) { return new uint3x2(lhs.c0 | rhs, lhs.c1 | rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator |(uint3x2 lhs, uint3x2 rhs) { return new uint3x2(lhs.c0 | rhs.c0, lhs.c1 | rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator --(uint3x2 val) { return new uint3x2(--val.c0, --val.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator /(uint lhs, uint3x2 rhs) { return new uint3x2(lhs / rhs.c0, lhs / rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator /(uint3x2 lhs, uint rhs) { return new uint3x2(lhs.c0 / rhs, lhs.c1 / rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator /(uint3x2 lhs, uint3x2 rhs) { return new uint3x2(lhs.c0 / rhs.c0, lhs.c1 / rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x2 operator ==(uint lhs, uint3x2 rhs) { return new bool3x2(lhs == rhs.c0, lhs == rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x2 operator ==(uint3x2 lhs, uint rhs) { return new bool3x2(lhs.c0 == rhs, lhs.c1 == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x2 operator ==(uint3x2 lhs, uint3x2 rhs) { return new bool3x2(lhs.c0 == rhs.c0, lhs.c1 == rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator ^(uint lhs, uint3x2 rhs) { return new uint3x2(lhs ^ rhs.c0, lhs ^ rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator ^(uint3x2 lhs, uint rhs) { return new uint3x2(lhs.c0 ^ rhs, lhs.c1 ^ rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator ^(uint3x2 lhs, uint3x2 rhs) { return new uint3x2(lhs.c0 ^ rhs.c0, lhs.c1 ^ rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint3x2(bool v) => new uint3x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint3x2(double v) => new uint3x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint3x2(int v) => new uint3x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint3x2(float v) => new uint3x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint3x2(bool3x2 v) => new uint3x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint3x2(double3x2 v) => new uint3x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint3x2(float3x2 v) => new uint3x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint3x2(int3x2 v) => new uint3x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x2 operator >(uint lhs, uint3x2 rhs) { return new bool3x2(lhs > rhs.c0, lhs > rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x2 operator >(uint3x2 lhs, uint rhs) { return new bool3x2(lhs.c0 > rhs, lhs.c1 > rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x2 operator >(uint3x2 lhs, uint3x2 rhs) { return new bool3x2(lhs.c0 > rhs.c0, lhs.c1 > rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x2 operator >=(uint lhs, uint3x2 rhs) { return new bool3x2(lhs >= rhs.c0, lhs >= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x2 operator >=(uint3x2 lhs, uint rhs) { return new bool3x2(lhs.c0 >= rhs, lhs.c1 >= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x2 operator >=(uint3x2 lhs, uint3x2 rhs) { return new bool3x2(lhs.c0 >= rhs.c0, lhs.c1 >= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator uint3x2(uint v) => new uint3x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator ++(uint3x2 val) { return new uint3x2(++val.c0, ++val.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x2 operator !=(uint lhs, uint3x2 rhs) { return new bool3x2(lhs != rhs.c0, lhs != rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x2 operator !=(uint3x2 lhs, uint rhs) { return new bool3x2(lhs.c0 != rhs, lhs.c1 != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x2 operator !=(uint3x2 lhs, uint3x2 rhs) { return new bool3x2(lhs.c0 != rhs.c0, lhs.c1 != rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator <<(uint3x2 x, int n) { return new uint3x2(x.c0 << n, x.c1 << n); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x2 operator <(uint lhs, uint3x2 rhs) { return new bool3x2(lhs < rhs.c0, lhs < rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x2 operator <(uint3x2 lhs, uint rhs) { return new bool3x2(lhs.c0 < rhs, lhs.c1 < rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x2 operator <(uint3x2 lhs, uint3x2 rhs) { return new bool3x2(lhs.c0 < rhs.c0, lhs.c1 < rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x2 operator <=(uint lhs, uint3x2 rhs) { return new bool3x2(lhs <= rhs.c0, lhs <= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x2 operator <=(uint3x2 lhs, uint rhs) { return new bool3x2(lhs.c0 <= rhs, lhs.c1 <= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x2 operator <=(uint3x2 lhs, uint3x2 rhs) { return new bool3x2(lhs.c0 <= rhs.c0, lhs.c1 <= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator %(uint lhs, uint3x2 rhs) { return new uint3x2(lhs % rhs.c0, lhs % rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator %(uint3x2 lhs, uint rhs) { return new uint3x2(lhs.c0 % rhs, lhs.c1 % rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator %(uint3x2 lhs, uint3x2 rhs) { return new uint3x2(lhs.c0 % rhs.c0, lhs.c1 % rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator *(uint lhs, uint3x2 rhs) { return new uint3x2(lhs * rhs.c0, lhs * rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator *(uint3x2 lhs, uint rhs) { return new uint3x2(lhs.c0 * rhs, lhs.c1 * rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator *(uint3x2 lhs, uint3x2 rhs) { return new uint3x2(lhs.c0 * rhs.c0, lhs.c1 * rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator ~(uint3x2 val) { return new uint3x2(~val.c0, ~val.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator >>(uint3x2 x, int n) { return new uint3x2(x.c0 >> n, x.c1 >> n); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator -(uint lhs, uint3x2 rhs) { return new uint3x2(lhs - rhs.c0, lhs - rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator -(uint3x2 lhs, uint rhs) { return new uint3x2(lhs.c0 - rhs, lhs.c1 - rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator -(uint3x2 lhs, uint3x2 rhs) { return new uint3x2(lhs.c0 - rhs.c0, lhs.c1 - rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator -(uint3x2 val) { return new uint3x2(-val.c0, -val.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 operator +(uint3x2 val) { return new uint3x2(+val.c0, +val.c1); }

        public unsafe ref uint3 this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 2) throw new ArgumentException("index must be between[0...1]");
#endif
                fixed (uint3x2* array = &this) { return ref ((uint3*)array)[index]; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(uint3x2 rhs) => c0.Equals(rhs.c0) && c1.Equals(rhs.c1);

        public override bool Equals(object o) => o is uint3x2 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("uint3x2({0}, {1},  {2}, {3},  {4}, {5})", c0.x, c1.x, c0.y, c1.y, c0.z, c1.z);
        public string ToString(string format, IFormatProvider formatProvider) => string.Format("uint3x2({0}, {1},  {2}, {3},  {4}, {5})", c0.x.ToString(format, formatProvider), c1.x.ToString(format, formatProvider), c0.y.ToString(format, formatProvider), c1.y.ToString(format, formatProvider), c0.z.ToString(format, formatProvider), c1.z.ToString(format, formatProvider));
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 uint3x2(bool v) => new uint3x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 uint3x2(double v) => new uint3x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 uint3x2(int v) => new uint3x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 uint3x2(float v) => new uint3x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 uint3x2(uint v) => new uint3x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 uint3x2(uint m00, uint m01, uint m10, uint m11, uint m20, uint m21) => new uint3x2(m00, m01, m10, m11, m20, m21);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 uint3x2(bool3x2 v) => new uint3x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 uint3x2(double3x2 v) => new uint3x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 uint3x2(float3x2 v) => new uint3x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 uint3x2(int3x2 v) => new uint3x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3x2 uint3x2(uint3 c0, uint3 c1) => new uint3x2(c0, c1);
    }
}
