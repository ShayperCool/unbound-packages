// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [DebuggerTypeProxy(typeof(float2.DebuggerProxy))]
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct float2 : IEquatable<float2>, IFormattable
    {
        public float x;
        public float y;
        public static readonly float2 zero;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2(bool v)
        {
            this.x = (v ? 1.0f : 0.0f);
            this.y = (v ? 1.0f : 0.0f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2(double v)
        {
            this.x = (float)v;
            this.y = (float)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2(int v)
        {
            this.x = (float)v;
            this.y = (float)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2(float v)
        {
            this.x = v;
            this.y = v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2(float x, float y)
        {
            this.x = x;
            this.y = y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2(uint v)
        {
            this.x = (float)v;
            this.y = (float)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2(bool2 v)
        {
            this.x = (v.x ? 1.0f : 0.0f);
            this.y = (v.y ? 1.0f : 0.0f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2(double2 v)
        {
            this.x = (float)v.x;
            this.y = (float)v.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2(float2 xy)
        {
            this.x = xy.x;
            this.y = xy.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2(half v)
        {
            this.x = (float)v;
            this.y = (float)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2(half2 v)
        {
            this.x = (float)v.x;
            this.y = (float)v.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2(int2 v)
        {
            this.x = (float)v.x;
            this.y = (float)v.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2(uint2 v)
        {
            this.x = (float)v.x;
            this.y = (float)v.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator +(float lhs, float2 rhs) { return new float2(lhs + rhs.x, lhs + rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator +(float2 lhs, float rhs) { return new float2(lhs.x + rhs, lhs.y + rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator +(float2 lhs, float2 rhs) { return new float2(lhs.x + rhs.x, lhs.y + rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator --(float2 val) { return new float2((float)(val.x - 1), (float)(val.y - 1)); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator /(float lhs, float2 rhs) { return new float2(lhs / rhs.x, lhs / rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator /(float2 lhs, float rhs) { return new float2(lhs.x / rhs, lhs.y / rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator /(float2 lhs, float2 rhs) { return new float2(lhs.x / rhs.x, lhs.y / rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator ==(float lhs, float2 rhs) { return new bool2(lhs == rhs.x, lhs == rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator ==(float2 lhs, float rhs) { return new bool2(lhs.x == rhs, lhs.y == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator ==(float2 lhs, float2 rhs) { return new bool2(lhs.x == rhs.x, lhs.y == rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float2(bool v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float2(double v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float2(bool2 v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float2(double2 v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >(float lhs, float2 rhs) { return new bool2(lhs > rhs.x, lhs > rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >(float2 lhs, float rhs) { return new bool2(lhs.x > rhs, lhs.y > rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >(float2 lhs, float2 rhs) { return new bool2(lhs.x > rhs.x, lhs.y > rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >=(float lhs, float2 rhs) { return new bool2(lhs >= rhs.x, lhs >= rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >=(float2 lhs, float rhs) { return new bool2(lhs.x >= rhs, lhs.y >= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator >=(float2 lhs, float2 rhs) { return new bool2(lhs.x >= rhs.x, lhs.y >= rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float2(int v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float2(float v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float2(uint v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float2(half v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float2(half2 v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float2(int2 v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float2(uint2 v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator ++(float2 val) { return new float2((float)(val.x + 1), (float)(val.y + 1)); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator !=(float lhs, float2 rhs) { return new bool2(lhs != rhs.x, lhs != rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator !=(float2 lhs, float rhs) { return new bool2(lhs.x != rhs, lhs.y != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator !=(float2 lhs, float2 rhs) { return new bool2(lhs.x != rhs.x, lhs.y != rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <(float lhs, float2 rhs) { return new bool2(lhs < rhs.x, lhs < rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <(float2 lhs, float rhs) { return new bool2(lhs.x < rhs, lhs.y < rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <(float2 lhs, float2 rhs) { return new bool2(lhs.x < rhs.x, lhs.y < rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <=(float lhs, float2 rhs) { return new bool2(lhs <= rhs.x, lhs <= rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <=(float2 lhs, float rhs) { return new bool2(lhs.x <= rhs, lhs.y <= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator <=(float2 lhs, float2 rhs) { return new bool2(lhs.x <= rhs.x, lhs.y <= rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator %(float lhs, float2 rhs) { return new float2(lhs % rhs.x, lhs % rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator %(float2 lhs, float rhs) { return new float2(lhs.x % rhs, lhs.y % rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator %(float2 lhs, float2 rhs) { return new float2(lhs.x % rhs.x, lhs.y % rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator *(float lhs, float2 rhs) { return new float2(lhs * rhs.x, lhs * rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator *(float2 lhs, float rhs) { return new float2(lhs.x * rhs, lhs.y * rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator *(float2 lhs, float2 rhs) { return new float2(lhs.x * rhs.x, lhs.y * rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator -(float lhs, float2 rhs) { return new float2(lhs - rhs.x, lhs - rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator -(float2 lhs, float rhs) { return new float2(lhs.x - rhs, lhs.y - rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator -(float2 lhs, float2 rhs) { return new float2(lhs.x - rhs.x, lhs.y - rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator -(float2 val) { return new float2(-val.x, -val.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 operator +(float2 val) { return val; }

        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float4 xxxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float4(x, x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float4 xxxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float4(x, x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float4 xxyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float4(x, x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float4 xxyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float4(x, x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float4 xyxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float4(x, y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float4 xyxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float4(x, y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float4 xyyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float4(x, y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float4 xyyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float4(x, y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float4 yxxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float4(y, x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float4 yxxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float4(y, x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float4 yxyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float4(y, x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float4 yxyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float4(y, x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float4 yyxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float4(y, y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float4 yyxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float4(y, y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float4 yyyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float4(y, y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float4 yyyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float4(y, y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float3 xxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float3(x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float3 xxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float3(x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float3 xyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float3(x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float3 xyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float3(x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float3 yxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float3(y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float3 yxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float3(y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float3 yyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float3(y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float3 yyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float3(y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float2 xx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float2(x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float2 xy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float2(x, y); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { x = value.x; y = value.y; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float2 yx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float2(y, x); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { y = value.x; x = value.y; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public float2 yy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new float2(y, y); }

        public unsafe float this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 2) throw new ArgumentException("index must be between[0...1]");
#endif
                fixed (float2* array = &this) { return ((float*)array)[index]; }
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 2) throw new ArgumentException("index must be between[0...1]");
#endif
                fixed (float2* array = &this) { ((float*)array)[index] = value; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(float2 rhs) => x == rhs.x && y == rhs.y;

        public override bool Equals(object o) => o is float2 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("float2({0}f, {1}f)", x, y);
        public string ToString(string format, IFormatProvider formatProvider) => string.Format("float2({0}f, {1}f)", x.ToString(format, formatProvider), y.ToString(format, formatProvider));

        internal sealed class DebuggerProxy
        {
            public float x;
            public float y;
            public DebuggerProxy(float2 v)
            {
                x = v.x;
                y = v.y;
            }
        }
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 float2(bool v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 float2(double v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 float2(int v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 float2(float v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 float2(float x, float y) => new float2(x, y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 float2(uint v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 float2(bool2 v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 float2(double2 v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 float2(float2 xy) => new float2(xy);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 float2(half v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 float2(half2 v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 float2(int2 v) => new float2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 float2(uint2 v) => new float2(v);
    }
}
