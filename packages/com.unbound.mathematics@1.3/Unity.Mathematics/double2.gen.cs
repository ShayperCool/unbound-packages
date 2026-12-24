// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [DebuggerTypeProxy(typeof(double2.DebuggerProxy))]
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct double2 : IEquatable<double2>, IFormattable
    {
        public double x;
        public double y;
        public static readonly double2 zero;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double2(bool v)
        {
            this.x = (v ? 1.0 : 0.0);
            this.y = (v ? 1.0 : 0.0);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double2(double v)
        {
            this.x = v;
            this.y = v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double2(double x, double y)
        {
            this.x = x;
            this.y = y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double2(int v)
        {
            this.x = (double)v;
            this.y = (double)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double2(float v)
        {
            this.x = (double)v;
            this.y = (double)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double2(uint v)
        {
            this.x = (double)v;
            this.y = (double)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double2(bool2 v)
        {
            this.x = (v.x ? 1.0 : 0.0);
            this.y = (v.y ? 1.0 : 0.0);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double2(double2 xy)
        {
            this.x = xy.x;
            this.y = xy.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double2(float2 v)
        {
            this.x = (double)v.x;
            this.y = (double)v.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double2(half v)
        {
            this.x = (double)v;
            this.y = (double)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double2(half2 v)
        {
            this.x = (double)v.x;
            this.y = (double)v.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double2(int2 v)
        {
            this.x = (double)v.x;
            this.y = (double)v.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double2(uint2 v)
        {
            this.x = (double)v.x;
            this.y = (double)v.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator +(double lhs, double2 rhs) { return new double2(lhs + rhs.x, lhs + rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator +(double2 lhs, double rhs) { return new double2(lhs.x + rhs, lhs.y + rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator +(double2 lhs, double2 rhs) { return new double2(lhs.x + rhs.x, lhs.y + rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator --(double2 val) { return new double2((double)(val.x - 1), (double)(val.y - 1)); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator /(double lhs, double2 rhs) { return new double2(lhs / rhs.x, lhs / rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator /(double2 lhs, double rhs) { return new double2(lhs.x / rhs, lhs.y / rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator /(double2 lhs, double2 rhs) { return new double2(lhs.x / rhs.x, lhs.y / rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator ==(double lhs, double2 rhs) { return new bool2(lhs == rhs.x, lhs == rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator ==(double2 lhs, double rhs) { return new bool2(lhs.x == rhs, lhs.y == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator ==(double2 lhs, double2 rhs) { return new bool2(lhs.x == rhs.x, lhs.y == rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator double2(bool v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator double2(bool2 v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >(double lhs, double2 rhs) { return new bool2(lhs > rhs.x, lhs > rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >(double2 lhs, double rhs) { return new bool2(lhs.x > rhs, lhs.y > rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >(double2 lhs, double2 rhs) { return new bool2(lhs.x > rhs.x, lhs.y > rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >=(double lhs, double2 rhs) { return new bool2(lhs >= rhs.x, lhs >= rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >=(double2 lhs, double rhs) { return new bool2(lhs.x >= rhs, lhs.y >= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >=(double2 lhs, double2 rhs) { return new bool2(lhs.x >= rhs.x, lhs.y >= rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double2(double v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double2(int v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double2(float v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double2(uint v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double2(float2 v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double2(half v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double2(half2 v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double2(int2 v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double2(uint2 v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator ++(double2 val) { return new double2((double)(val.x + 1), (double)(val.y + 1)); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator !=(double lhs, double2 rhs) { return new bool2(lhs != rhs.x, lhs != rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator !=(double2 lhs, double rhs) { return new bool2(lhs.x != rhs, lhs.y != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator !=(double2 lhs, double2 rhs) { return new bool2(lhs.x != rhs.x, lhs.y != rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <(double lhs, double2 rhs) { return new bool2(lhs < rhs.x, lhs < rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <(double2 lhs, double rhs) { return new bool2(lhs.x < rhs, lhs.y < rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <(double2 lhs, double2 rhs) { return new bool2(lhs.x < rhs.x, lhs.y < rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <=(double lhs, double2 rhs) { return new bool2(lhs <= rhs.x, lhs <= rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <=(double2 lhs, double rhs) { return new bool2(lhs.x <= rhs, lhs.y <= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <=(double2 lhs, double2 rhs) { return new bool2(lhs.x <= rhs.x, lhs.y <= rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator %(double lhs, double2 rhs) { return new double2(lhs % rhs.x, lhs % rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator %(double2 lhs, double rhs) { return new double2(lhs.x % rhs, lhs.y % rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator %(double2 lhs, double2 rhs) { return new double2(lhs.x % rhs.x, lhs.y % rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator *(double lhs, double2 rhs) { return new double2(lhs * rhs.x, lhs * rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator *(double2 lhs, double rhs) { return new double2(lhs.x * rhs, lhs.y * rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator *(double2 lhs, double2 rhs) { return new double2(lhs.x * rhs.x, lhs.y * rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator -(double lhs, double2 rhs) { return new double2(lhs - rhs.x, lhs - rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator -(double2 lhs, double rhs) { return new double2(lhs.x - rhs, lhs.y - rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator -(double2 lhs, double2 rhs) { return new double2(lhs.x - rhs.x, lhs.y - rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator -(double2 val) { return new double2(-val.x, -val.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 operator +(double2 val) { return val; }

        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double4 xxxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double4(x, x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double4 xxxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double4(x, x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double4 xxyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double4(x, x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double4 xxyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double4(x, x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double4 xyxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double4(x, y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double4 xyxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double4(x, y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double4 xyyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double4(x, y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double4 xyyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double4(x, y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double4 yxxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double4(y, x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double4 yxxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double4(y, x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double4 yxyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double4(y, x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double4 yxyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double4(y, x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double4 yyxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double4(y, y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double4 yyxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double4(y, y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double4 yyyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double4(y, y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double4 yyyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double4(y, y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double3 xxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double3(x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double3 xxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double3(x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double3 xyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double3(x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double3 xyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double3(x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double3 yxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double3(y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double3 yxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double3(y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double3 yyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double3(y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double3 yyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double3(y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double2 xx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double2(x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double2 xy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double2(x, y); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { x = value.x; y = value.y; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double2 yx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double2(y, x); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { y = value.x; x = value.y; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public double2 yy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new double2(y, y); }

        public unsafe double this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 2) throw new ArgumentException("index must be between[0...1]");
#endif
                fixed (double2* array = &this) { return ((double*)array)[index]; }
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 2) throw new ArgumentException("index must be between[0...1]");
#endif
                fixed (double2* array = &this) { ((double*)array)[index] = value; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(double2 rhs) => x == rhs.x && y == rhs.y;

        public override bool Equals(object o) => o is double2 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("double2({0}, {1})", x, y);
        public string ToString(string format, IFormatProvider formatProvider) => string.Format("double2({0}, {1})", x.ToString(format, formatProvider), y.ToString(format, formatProvider));

        internal sealed class DebuggerProxy
        {
            public double x;
            public double y;
            public DebuggerProxy(double2 v)
            {
                x = v.x;
                y = v.y;
            }
        }
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 double2(bool v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 double2(double v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 double2(double x, double y) => new double2(x, y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 double2(int v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 double2(float v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 double2(uint v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 double2(bool2 v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 double2(double2 xy) => new double2(xy);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 double2(float2 v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 double2(half v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 double2(half2 v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 double2(int2 v) => new double2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 double2(uint2 v) => new double2(v);
    }
}
