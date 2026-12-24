// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [DebuggerTypeProxy(typeof(half3.DebuggerProxy))]
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct half3 : IEquatable<half3>, IFormattable
    {
        public half x;
        public half y;
        public half z;
        public static readonly half3 zero;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half3(double v)
        {
            this.x = new half(v);
            this.y = new half(v);
            this.z = new half(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half3(float v)
        {
            this.x = new half(v);
            this.y = new half(v);
            this.z = new half(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half3(double3 v)
        {
            this.x = new half(v.x);
            this.y = new half(v.y);
            this.z = new half(v.z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half3(float3 v)
        {
            this.x = new half(v.x);
            this.y = new half(v.y);
            this.z = new half(v.z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half3(half v)
        {
            this.x = v;
            this.y = v;
            this.z = v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half3(half x, half y, half z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half3(half x, half2 yz)
        {
            this.x = x;
            this.y = yz.x;
            this.z = yz.y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half3(half2 xy, half z)
        {
            this.x = xy.x;
            this.y = xy.y;
            this.z = z;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half3(half3 xyz)
        {
            this.x = xyz.x;
            this.y = xyz.y;
            this.z = xyz.z;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3 operator ==(half lhs, half3 rhs) { return new bool3(lhs == rhs.x, lhs == rhs.y, lhs == rhs.z); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3 operator ==(half3 lhs, half rhs) { return new bool3(lhs.x == rhs, lhs.y == rhs, lhs.z == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3 operator ==(half3 lhs, half3 rhs) { return new bool3(lhs.x == rhs.x, lhs.y == rhs.y, lhs.z == rhs.z); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator half3(double v) => new half3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator half3(float v) => new half3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator half3(double3 v) => new half3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator half3(float3 v) => new half3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator half3(half v) => new half3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3 operator !=(half lhs, half3 rhs) { return new bool3(lhs != rhs.x, lhs != rhs.y, lhs != rhs.z); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3 operator !=(half3 lhs, half rhs) { return new bool3(lhs.x != rhs, lhs.y != rhs, lhs.z != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3 operator !=(half3 lhs, half3 rhs) { return new bool3(lhs.x != rhs.x, lhs.y != rhs.y, lhs.z != rhs.z); }

        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xxxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xxxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xxxz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, x, x, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xxyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xxyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xxyz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, x, y, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xxzx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, x, z, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xxzy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, x, z, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xxzz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, x, z, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xyxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xyxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xyxz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, y, x, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xyyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xyyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xyyz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, y, y, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xyzx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, y, z, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xyzy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, y, z, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xyzz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, y, z, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xzxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, z, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xzxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, z, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xzxz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, z, x, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xzyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, z, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xzyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, z, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xzyz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, z, y, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xzzx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, z, z, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xzzy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, z, z, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 xzzz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(x, z, z, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yxxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yxxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yxxz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, x, x, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yxyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yxyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yxyz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, x, y, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yxzx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, x, z, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yxzy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, x, z, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yxzz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, x, z, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yyxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yyxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yyxz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, y, x, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yyyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yyyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yyyz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, y, y, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yyzx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, y, z, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yyzy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, y, z, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yyzz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, y, z, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yzxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, z, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yzxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, z, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yzxz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, z, x, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yzyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, z, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yzyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, z, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yzyz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, z, y, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yzzx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, z, z, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yzzy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, z, z, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 yzzz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(y, z, z, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zxxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zxxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zxxz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, x, x, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zxyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zxyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zxyz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, x, y, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zxzx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, x, z, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zxzy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, x, z, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zxzz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, x, z, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zyxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zyxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zyxz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, y, x, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zyyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zyyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zyyz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, y, y, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zyzx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, y, z, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zyzy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, y, z, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zyzz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, y, z, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zzxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, z, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zzxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, z, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zzxz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, z, x, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zzyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, z, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zzyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, z, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zzyz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, z, y, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zzzx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, z, z, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zzzy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, z, z, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half4 zzzz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half4(z, z, z, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 xxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(x, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 xxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(x, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 xxz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(x, x, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 xyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(x, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 xyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(x, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 xyz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(x, y, z); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { x = value.x; y = value.y; z = value.z; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 xzx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(x, z, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 xzy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(x, z, y); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { x = value.x; z = value.y; y = value.z; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 xzz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(x, z, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 yxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(y, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 yxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(y, x, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 yxz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(y, x, z); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { y = value.x; x = value.y; z = value.z; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 yyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(y, y, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 yyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(y, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 yyz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(y, y, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 yzx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(y, z, x); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { y = value.x; z = value.y; x = value.z; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 yzy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(y, z, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 yzz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(y, z, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 zxx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(z, x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 zxy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(z, x, y); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { z = value.x; x = value.y; y = value.z; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 zxz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(z, x, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 zyx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(z, y, x); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { z = value.x; y = value.y; x = value.z; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 zyy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(z, y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 zyz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(z, y, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 zzx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(z, z, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 zzy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(z, z, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half3 zzz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half3(z, z, z); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half2 xx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half2(x, x); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half2 xy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half2(x, y); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { x = value.x; y = value.y; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half2 xz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half2(x, z); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { x = value.x; z = value.y; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half2 yx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half2(y, x); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { y = value.x; x = value.y; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half2 yy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half2(y, y); }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half2 yz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half2(y, z); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { y = value.x; z = value.y; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half2 zx { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half2(z, x); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { z = value.x; x = value.y; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half2 zy { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half2(z, y); [MethodImpl(MethodImplOptions.AggressiveInlining)] set { z = value.x; y = value.y; } }
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public half2 zz { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new half2(z, z); }

        public unsafe half this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 3) throw new ArgumentException("index must be between[0...2]");
#endif
                fixed (half3* array = &this) { return ((half*)array)[index]; }
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 3) throw new ArgumentException("index must be between[0...2]");
#endif
                fixed (half3* array = &this) { ((half*)array)[index] = value; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(half3 rhs) => x == rhs.x && y == rhs.y && z == rhs.z;

        public override bool Equals(object o) => o is half3 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("half3({0}, {1}, {2})", x, y, z);
        public string ToString(string format, IFormatProvider formatProvider) => string.Format("half3({0}, {1}, {2})", x.ToString(format, formatProvider), y.ToString(format, formatProvider), z.ToString(format, formatProvider));

        internal sealed class DebuggerProxy
        {
            public half x;
            public half y;
            public half z;
            public DebuggerProxy(half3 v)
            {
                x = v.x;
                y = v.y;
                z = v.z;
            }
        }
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half3 half3(double v) => new half3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half3 half3(float v) => new half3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half3 half3(double3 v) => new half3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half3 half3(float3 v) => new half3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half3 half3(half v) => new half3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half3 half3(half x, half y, half z) => new half3(x, y, z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half3 half3(half x, half2 yz) => new half3(x, yz);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half3 half3(half2 xy, half z) => new half3(xy, z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half3 half3(half3 xyz) => new half3(xyz);
    }
}
