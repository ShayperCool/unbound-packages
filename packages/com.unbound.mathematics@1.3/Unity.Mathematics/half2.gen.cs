// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [DebuggerTypeProxy(typeof(half2.DebuggerProxy))]
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct half2 : IEquatable<half2>, IFormattable
    {
        public half x;
        public half y;
        public static readonly half2 zero;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half2(double v)
        {
            this.x = new half(v);
            this.y = new half(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half2(float v)
        {
            this.x = new half(v);
            this.y = new half(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half2(double2 v)
        {
            this.x = new half(v.x);
            this.y = new half(v.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half2(float2 v)
        {
            this.x = new half(v.x);
            this.y = new half(v.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half2(half v)
        {
            this.x = v;
            this.y = v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half2(half x, half y)
        {
            this.x = x;
            this.y = y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half2(half2 xy)
        {
            this.x = xy.x;
            this.y = xy.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator ==(half lhs, half2 rhs) { return new bool2(lhs == rhs.x, lhs == rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator ==(half2 lhs, half rhs) { return new bool2(lhs.x == rhs, lhs.y == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator ==(half2 lhs, half2 rhs) { return new bool2(lhs.x == rhs.x, lhs.y == rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator half2(double v) => new half2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator half2(float v) => new half2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator half2(double2 v) => new half2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator half2(float2 v) => new half2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator half2(half v) => new half2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator !=(half lhs, half2 rhs) { return new bool2(lhs != rhs.x, lhs != rhs.y); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator !=(half2 lhs, half rhs) { return new bool2(lhs.x != rhs, lhs.y != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 operator !=(half2 lhs, half2 rhs) { return new bool2(lhs.x != rhs.x, lhs.y != rhs.y); }

        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xxxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xxxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xxyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xxyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xyxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xyxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xyyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xyyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yxxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yxxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yxyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yxyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yyxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yyxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yyyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yyyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 xxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 xxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 xyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 xyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 yxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 yxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 yyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 yyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half2 xx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half2(x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half2 xy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half2(x, y); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { x = value.x; y = value.y; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half2 yx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half2(y, x); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { y = value.x; x = value.y; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half2 yy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half2(y, y); }

        public unsafe half this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 2) throw new ArgumentException("index must be between[0...1]");
#endif
                fixed (half2* array = &this) { return ((half*)array)[index]; }
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 2) throw new ArgumentException("index must be between[0...1]");
#endif
                fixed (half2* array = &this) { ((half*)array)[index] = value; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(half2 rhs) => x == rhs.x && y == rhs.y;

        public override bool Equals(object o) => o is half2 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("half2({0}, {1})", x, y);
        public string ToString(string format, IFormatProvider formatProvider) => string.Format("half2({0}, {1})", x.ToString(format, formatProvider), y.ToString(format, formatProvider));

        internal sealed class DebuggerProxy
        {
            public half x;
            public half y;
            public DebuggerProxy(half2 v)
            {
                x = v.x;
                y = v.y;
            }
        }
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half2 half2(double v) => new half2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half2 half2(float v) => new half2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half2 half2(double2 v) => new half2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half2 half2(float2 v) => new half2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half2 half2(half v) => new half2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half2 half2(half x, half y) => new half2(x, y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half2 half2(half2 xy) => new half2(xy);
    }
}
