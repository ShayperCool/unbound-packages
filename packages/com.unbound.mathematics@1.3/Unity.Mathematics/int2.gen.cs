// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [DebuggerTypeProxy(typeof(int2.DebuggerProxy))]
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct int2 : IEquatable<int2>, IFormattable
    {
        public int x;
        public int y;
        public static readonly int2 zero;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2(bool v)
        {
            this.x = (v ? 1 : 0);
            this.y = (v ? 1 : 0);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2(double v)
        {
            this.x = (int)v;
            this.y = (int)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2(int v)
        {
            this.x = v;
            this.y = v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2(int x, int y)
        {
            this.x = x;
            this.y = y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2(float v)
        {
            this.x = (int)v;
            this.y = (int)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2(uint v)
        {
            this.x = (int)v;
            this.y = (int)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2(bool2 v)
        {
            this.x = (v.x ? 1 : 0);
            this.y = (v.y ? 1 : 0);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2(double2 v)
        {
            this.x = (int)v.x;
            this.y = (int)v.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2(float2 v)
        {
            this.x = (int)v.x;
            this.y = (int)v.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2(int2 xy)
        {
            this.x = xy.x;
            this.y = xy.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2(uint2 v)
        {
            this.x = (int)v.x;
            this.y = (int)v.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator +(int lhs, int2 rhs) { return new int2(lhs + rhs.x, lhs + rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator +(int2 lhs, int rhs) { return new int2(lhs.x + rhs, lhs.y + rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator +(int2 lhs, int2 rhs) { return new int2(lhs.x + rhs.x, lhs.y + rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator &(int lhs, int2 rhs) { return new int2(lhs & rhs.x, lhs & rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator &(int2 lhs, int rhs) { return new int2(lhs.x & rhs, lhs.y & rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator &(int2 lhs, int2 rhs) { return new int2(lhs.x & rhs.x, lhs.y & rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator |(int lhs, int2 rhs) { return new int2(lhs | rhs.x, lhs | rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator |(int2 lhs, int rhs) { return new int2(lhs.x | rhs, lhs.y | rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator |(int2 lhs, int2 rhs) { return new int2(lhs.x | rhs.x, lhs.y | rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator --(int2 val) { return new int2((int)(val.x - 1), (int)(val.y - 1)); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator /(int lhs, int2 rhs) { return new int2(lhs / rhs.x, lhs / rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator /(int2 lhs, int rhs) { return new int2(lhs.x / rhs, lhs.y / rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator /(int2 lhs, int2 rhs) { return new int2(lhs.x / rhs.x, lhs.y / rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator ==(int lhs, int2 rhs) { return new bool2(lhs == rhs.x, lhs == rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator ==(int2 lhs, int rhs) { return new bool2(lhs.x == rhs, lhs.y == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator ==(int2 lhs, int2 rhs) { return new bool2(lhs.x == rhs.x, lhs.y == rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator ^(int lhs, int2 rhs) { return new int2(lhs ^ rhs.x, lhs ^ rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator ^(int2 lhs, int rhs) { return new int2(lhs.x ^ rhs, lhs.y ^ rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator ^(int2 lhs, int2 rhs) { return new int2(lhs.x ^ rhs.x, lhs.y ^ rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int2(bool v) => new int2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int2(double v) => new int2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int2(float v) => new int2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int2(uint v) => new int2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int2(bool2 v) => new int2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int2(double2 v) => new int2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int2(float2 v) => new int2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int2(uint2 v) => new int2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >(int lhs, int2 rhs) { return new bool2(lhs > rhs.x, lhs > rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >(int2 lhs, int rhs) { return new bool2(lhs.x > rhs, lhs.y > rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >(int2 lhs, int2 rhs) { return new bool2(lhs.x > rhs.x, lhs.y > rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >=(int lhs, int2 rhs) { return new bool2(lhs >= rhs.x, lhs >= rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >=(int2 lhs, int rhs) { return new bool2(lhs.x >= rhs, lhs.y >= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >=(int2 lhs, int2 rhs) { return new bool2(lhs.x >= rhs.x, lhs.y >= rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator int2(int v) => new int2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator ++(int2 val) { return new int2((int)(val.x + 1), (int)(val.y + 1)); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator !=(int lhs, int2 rhs) { return new bool2(lhs != rhs.x, lhs != rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator !=(int2 lhs, int rhs) { return new bool2(lhs.x != rhs, lhs.y != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator !=(int2 lhs, int2 rhs) { return new bool2(lhs.x != rhs.x, lhs.y != rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator <<(int2 x, int n) { return new int2(x.x << n, x.y << n); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <(int lhs, int2 rhs) { return new bool2(lhs < rhs.x, lhs < rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <(int2 lhs, int rhs) { return new bool2(lhs.x < rhs, lhs.y < rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <(int2 lhs, int2 rhs) { return new bool2(lhs.x < rhs.x, lhs.y < rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <=(int lhs, int2 rhs) { return new bool2(lhs <= rhs.x, lhs <= rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <=(int2 lhs, int rhs) { return new bool2(lhs.x <= rhs, lhs.y <= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <=(int2 lhs, int2 rhs) { return new bool2(lhs.x <= rhs.x, lhs.y <= rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator %(int lhs, int2 rhs) { return new int2(lhs % rhs.x, lhs % rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator %(int2 lhs, int rhs) { return new int2(lhs.x % rhs, lhs.y % rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator %(int2 lhs, int2 rhs) { return new int2(lhs.x % rhs.x, lhs.y % rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator *(int lhs, int2 rhs) { return new int2(lhs * rhs.x, lhs * rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator *(int2 lhs, int rhs) { return new int2(lhs.x * rhs, lhs.y * rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator *(int2 lhs, int2 rhs) { return new int2(lhs.x * rhs.x, lhs.y * rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator ~(int2 val) { return new int2(~val.x, ~val.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator >>(int2 x, int n) { return new int2(x.x >> n, x.y >> n); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator -(int lhs, int2 rhs) { return new int2(lhs - rhs.x, lhs - rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator -(int2 lhs, int rhs) { return new int2(lhs.x - rhs, lhs.y - rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator -(int2 lhs, int2 rhs) { return new int2(lhs.x - rhs.x, lhs.y - rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator -(int2 val) { return new int2(-val.x, -val.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 operator +(int2 val) { return val; }

        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int4 xxxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int4(x, x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int4 xxxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int4(x, x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int4 xxyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int4(x, x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int4 xxyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int4(x, x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int4 xyxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int4(x, y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int4 xyxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int4(x, y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int4 xyyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int4(x, y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int4 xyyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int4(x, y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int4 yxxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int4(y, x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int4 yxxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int4(y, x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int4 yxyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int4(y, x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int4 yxyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int4(y, x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int4 yyxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int4(y, y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int4 yyxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int4(y, y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int4 yyyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int4(y, y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int4 yyyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int4(y, y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int3 xxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int3(x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int3 xxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int3(x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int3 xyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int3(x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int3 xyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int3(x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int3 yxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int3(y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int3 yxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int3(y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int3 yyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int3(y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int3 yyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int3(y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int2 xx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int2(x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int2 xy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int2(x, y); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { x = value.x; y = value.y; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int2 yx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int2(y, x); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { y = value.x; x = value.y; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int2 yy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new int2(y, y); }

        public unsafe int this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 2) throw new ArgumentException("index must be between[0...1]");
#endif
                fixed (int2* array = &this) { return ((int*)array)[index]; }
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 2) throw new ArgumentException("index must be between[0...1]");
#endif
                fixed (int2* array = &this) { ((int*)array)[index] = value; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(int2 rhs) => x == rhs.x && y == rhs.y;

        public override bool Equals(object o) => o is int2 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("int2({0}, {1})", x, y);
        public string ToString(string format, IFormatProvider formatProvider) => string.Format("int2({0}, {1})", x.ToString(format, formatProvider), y.ToString(format, formatProvider));

        internal sealed class DebuggerProxy
        {
            public int x;
            public int y;
            public DebuggerProxy(int2 v)
            {
                x = v.x;
                y = v.y;
            }
        }
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 int2(bool v) => new int2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 int2(double v) => new int2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 int2(int v) => new int2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 int2(int x, int y) => new int2(x, y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 int2(float v) => new int2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 int2(uint v) => new int2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 int2(bool2 v) => new int2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 int2(double2 v) => new int2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 int2(float2 v) => new int2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 int2(int2 xy) => new int2(xy);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 int2(uint2 v) => new int2(v);
    }
}
