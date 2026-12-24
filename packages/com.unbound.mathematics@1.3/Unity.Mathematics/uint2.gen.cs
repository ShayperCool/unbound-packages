// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [DebuggerTypeProxy(typeof(uint2.DebuggerProxy))]
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct uint2 : IEquatable<uint2>, IFormattable
    {
        public uint x;
        public uint y;
        public static readonly uint2 zero;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2(bool v)
        {
            this.x = (v ? 1u : 0u);
            this.y = (v ? 1u : 0u);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2(double v)
        {
            this.x = (uint)v;
            this.y = (uint)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2(int v)
        {
            this.x = (uint)v;
            this.y = (uint)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2(float v)
        {
            this.x = (uint)v;
            this.y = (uint)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2(uint v)
        {
            this.x = v;
            this.y = v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2(uint x, uint y)
        {
            this.x = x;
            this.y = y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2(bool2 v)
        {
            this.x = (v.x ? 1u : 0u);
            this.y = (v.y ? 1u : 0u);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2(double2 v)
        {
            this.x = (uint)v.x;
            this.y = (uint)v.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2(float2 v)
        {
            this.x = (uint)v.x;
            this.y = (uint)v.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2(int2 v)
        {
            this.x = (uint)v.x;
            this.y = (uint)v.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2(uint2 xy)
        {
            this.x = xy.x;
            this.y = xy.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator +(uint lhs, uint2 rhs) { return new uint2(lhs + rhs.x, lhs + rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator +(uint2 lhs, uint rhs) { return new uint2(lhs.x + rhs, lhs.y + rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator +(uint2 lhs, uint2 rhs) { return new uint2(lhs.x + rhs.x, lhs.y + rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator &(uint lhs, uint2 rhs) { return new uint2(lhs & rhs.x, lhs & rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator &(uint2 lhs, uint rhs) { return new uint2(lhs.x & rhs, lhs.y & rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator &(uint2 lhs, uint2 rhs) { return new uint2(lhs.x & rhs.x, lhs.y & rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator |(uint lhs, uint2 rhs) { return new uint2(lhs | rhs.x, lhs | rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator |(uint2 lhs, uint rhs) { return new uint2(lhs.x | rhs, lhs.y | rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator |(uint2 lhs, uint2 rhs) { return new uint2(lhs.x | rhs.x, lhs.y | rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator --(uint2 val) { return new uint2((uint)(val.x - 1), (uint)(val.y - 1)); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator /(uint lhs, uint2 rhs) { return new uint2(lhs / rhs.x, lhs / rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator /(uint2 lhs, uint rhs) { return new uint2(lhs.x / rhs, lhs.y / rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator /(uint2 lhs, uint2 rhs) { return new uint2(lhs.x / rhs.x, lhs.y / rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator ==(uint lhs, uint2 rhs) { return new bool2(lhs == rhs.x, lhs == rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator ==(uint2 lhs, uint rhs) { return new bool2(lhs.x == rhs, lhs.y == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator ==(uint2 lhs, uint2 rhs) { return new bool2(lhs.x == rhs.x, lhs.y == rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator ^(uint lhs, uint2 rhs) { return new uint2(lhs ^ rhs.x, lhs ^ rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator ^(uint2 lhs, uint rhs) { return new uint2(lhs.x ^ rhs, lhs.y ^ rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator ^(uint2 lhs, uint2 rhs) { return new uint2(lhs.x ^ rhs.x, lhs.y ^ rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint2(bool v) => new uint2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint2(double v) => new uint2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint2(int v) => new uint2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint2(float v) => new uint2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint2(bool2 v) => new uint2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint2(double2 v) => new uint2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint2(float2 v) => new uint2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint2(int2 v) => new uint2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >(uint lhs, uint2 rhs) { return new bool2(lhs > rhs.x, lhs > rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >(uint2 lhs, uint rhs) { return new bool2(lhs.x > rhs, lhs.y > rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >(uint2 lhs, uint2 rhs) { return new bool2(lhs.x > rhs.x, lhs.y > rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >=(uint lhs, uint2 rhs) { return new bool2(lhs >= rhs.x, lhs >= rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >=(uint2 lhs, uint rhs) { return new bool2(lhs.x >= rhs, lhs.y >= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >=(uint2 lhs, uint2 rhs) { return new bool2(lhs.x >= rhs.x, lhs.y >= rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator uint2(uint v) => new uint2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator ++(uint2 val) { return new uint2((uint)(val.x + 1), (uint)(val.y + 1)); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator !=(uint lhs, uint2 rhs) { return new bool2(lhs != rhs.x, lhs != rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator !=(uint2 lhs, uint rhs) { return new bool2(lhs.x != rhs, lhs.y != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator !=(uint2 lhs, uint2 rhs) { return new bool2(lhs.x != rhs.x, lhs.y != rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator <<(uint2 x, int n) { return new uint2(x.x << n, x.y << n); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <(uint lhs, uint2 rhs) { return new bool2(lhs < rhs.x, lhs < rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <(uint2 lhs, uint rhs) { return new bool2(lhs.x < rhs, lhs.y < rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <(uint2 lhs, uint2 rhs) { return new bool2(lhs.x < rhs.x, lhs.y < rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <=(uint lhs, uint2 rhs) { return new bool2(lhs <= rhs.x, lhs <= rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <=(uint2 lhs, uint rhs) { return new bool2(lhs.x <= rhs, lhs.y <= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <=(uint2 lhs, uint2 rhs) { return new bool2(lhs.x <= rhs.x, lhs.y <= rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator %(uint lhs, uint2 rhs) { return new uint2(lhs % rhs.x, lhs % rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator %(uint2 lhs, uint rhs) { return new uint2(lhs.x % rhs, lhs.y % rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator %(uint2 lhs, uint2 rhs) { return new uint2(lhs.x % rhs.x, lhs.y % rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator *(uint lhs, uint2 rhs) { return new uint2(lhs * rhs.x, lhs * rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator *(uint2 lhs, uint rhs) { return new uint2(lhs.x * rhs, lhs.y * rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator *(uint2 lhs, uint2 rhs) { return new uint2(lhs.x * rhs.x, lhs.y * rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator ~(uint2 val) { return new uint2(~val.x, ~val.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator >>(uint2 x, int n) { return new uint2(x.x >> n, x.y >> n); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator -(uint lhs, uint2 rhs) { return new uint2(lhs - rhs.x, lhs - rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator -(uint2 lhs, uint rhs) { return new uint2(lhs.x - rhs, lhs.y - rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator -(uint2 lhs, uint2 rhs) { return new uint2(lhs.x - rhs.x, lhs.y - rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator -(uint2 val) { return new uint2(unchecked(0u - val.x), unchecked(0u - val.y)); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 operator +(uint2 val) { return new uint2(+val.x, +val.y); }

        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint4 xxxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint4(x, x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint4 xxxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint4(x, x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint4 xxyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint4(x, x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint4 xxyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint4(x, x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint4 xyxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint4(x, y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint4 xyxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint4(x, y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint4 xyyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint4(x, y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint4 xyyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint4(x, y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint4 yxxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint4(y, x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint4 yxxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint4(y, x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint4 yxyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint4(y, x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint4 yxyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint4(y, x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint4 yyxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint4(y, y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint4 yyxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint4(y, y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint4 yyyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint4(y, y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint4 yyyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint4(y, y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint3 xxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint3(x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint3 xxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint3(x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint3 xyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint3(x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint3 xyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint3(x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint3 yxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint3(y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint3 yxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint3(y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint3 yyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint3(y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint3 yyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint3(y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint2 xx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint2(x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint2 xy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint2(x, y); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { x = value.x; y = value.y; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint2 yx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint2(y, x); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { y = value.x; x = value.y; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public uint2 yy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new uint2(y, y); }

        public unsafe uint this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 2) throw new ArgumentException("index must be between[0...1]");
#endif
                fixed (uint2* array = &this) { return ((uint*)array)[index]; }
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 2) throw new ArgumentException("index must be between[0...1]");
#endif
                fixed (uint2* array = &this) { ((uint*)array)[index] = value; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(uint2 rhs) => x == rhs.x && y == rhs.y;

        public override bool Equals(object o) => o is uint2 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("uint2({0}, {1})", x, y);
        public string ToString(string format, IFormatProvider formatProvider) => string.Format("uint2({0}, {1})", x.ToString(format, formatProvider), y.ToString(format, formatProvider));

        internal sealed class DebuggerProxy
        {
            public uint x;
            public uint y;
            public DebuggerProxy(uint2 v)
            {
                x = v.x;
                y = v.y;
            }
        }
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 uint2(bool v) => new uint2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 uint2(double v) => new uint2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 uint2(int v) => new uint2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 uint2(float v) => new uint2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 uint2(uint v) => new uint2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 uint2(uint x, uint y) => new uint2(x, y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 uint2(bool2 v) => new uint2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 uint2(double2 v) => new uint2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 uint2(float2 v) => new uint2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 uint2(int2 v) => new uint2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 uint2(uint2 xy) => new uint2(xy);
    }
}
