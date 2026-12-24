// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct float4x2 : IEquatable<float4x2>, IFormattable
    {
        public float4 c0;
        public float4 c1;
        public static readonly float4x2 zero;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float4x2(bool v)
        {
            this.c0 = new float4(v);
            this.c1 = new float4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float4x2(double v)
        {
            this.c0 = new float4(v);
            this.c1 = new float4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float4x2(int v)
        {
            this.c0 = new float4(v);
            this.c1 = new float4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float4x2(float v)
        {
            this.c0 = new float4(v);
            this.c1 = new float4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float4x2(float m00, float m01, float m10, float m11, float m20, float m21, float m30, float m31)
        {
            this.c0 = new float4(m00, m10, m20, m30);
            this.c1 = new float4(m01, m11, m21, m31);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float4x2(uint v)
        {
            this.c0 = new float4(v);
            this.c1 = new float4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float4x2(bool4x2 v)
        {
            this.c0 = new float4(v.c0);
            this.c1 = new float4(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float4x2(double4x2 v)
        {
            this.c0 = new float4(v.c0);
            this.c1 = new float4(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float4x2(float4 c0, float4 c1)
        {
            this.c0 = c0;
            this.c1 = c1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float4x2(int4x2 v)
        {
            this.c0 = new float4(v.c0);
            this.c1 = new float4(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float4x2(uint4x2 v)
        {
            this.c0 = new float4(v.c0);
            this.c1 = new float4(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator +(float lhs, float4x2 rhs) { return new float4x2(lhs + rhs.c0, lhs + rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator +(float4x2 lhs, float rhs) { return new float4x2(lhs.c0 + rhs, lhs.c1 + rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator +(float4x2 lhs, float4x2 rhs) { return new float4x2(lhs.c0 + rhs.c0, lhs.c1 + rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator --(float4x2 val) { return new float4x2(--val.c0, --val.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator /(float lhs, float4x2 rhs) { return new float4x2(lhs / rhs.c0, lhs / rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator /(float4x2 lhs, float rhs) { return new float4x2(lhs.c0 / rhs, lhs.c1 / rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator /(float4x2 lhs, float4x2 rhs) { return new float4x2(lhs.c0 / rhs.c0, lhs.c1 / rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator ==(float lhs, float4x2 rhs) { return new bool4x2(lhs == rhs.c0, lhs == rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator ==(float4x2 lhs, float rhs) { return new bool4x2(lhs.c0 == rhs, lhs.c1 == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator ==(float4x2 lhs, float4x2 rhs) { return new bool4x2(lhs.c0 == rhs.c0, lhs.c1 == rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float4x2(bool v) => new float4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float4x2(double v) => new float4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float4x2(bool4x2 v) => new float4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float4x2(double4x2 v) => new float4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator >(float lhs, float4x2 rhs) { return new bool4x2(lhs > rhs.c0, lhs > rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator >(float4x2 lhs, float rhs) { return new bool4x2(lhs.c0 > rhs, lhs.c1 > rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator >(float4x2 lhs, float4x2 rhs) { return new bool4x2(lhs.c0 > rhs.c0, lhs.c1 > rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator >=(float lhs, float4x2 rhs) { return new bool4x2(lhs >= rhs.c0, lhs >= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator >=(float4x2 lhs, float rhs) { return new bool4x2(lhs.c0 >= rhs, lhs.c1 >= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator >=(float4x2 lhs, float4x2 rhs) { return new bool4x2(lhs.c0 >= rhs.c0, lhs.c1 >= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float4x2(int v) => new float4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float4x2(float v) => new float4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float4x2(uint v) => new float4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float4x2(int4x2 v) => new float4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float4x2(uint4x2 v) => new float4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator ++(float4x2 val) { return new float4x2(++val.c0, ++val.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator !=(float lhs, float4x2 rhs) { return new bool4x2(lhs != rhs.c0, lhs != rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator !=(float4x2 lhs, float rhs) { return new bool4x2(lhs.c0 != rhs, lhs.c1 != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator !=(float4x2 lhs, float4x2 rhs) { return new bool4x2(lhs.c0 != rhs.c0, lhs.c1 != rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator <(float lhs, float4x2 rhs) { return new bool4x2(lhs < rhs.c0, lhs < rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator <(float4x2 lhs, float rhs) { return new bool4x2(lhs.c0 < rhs, lhs.c1 < rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator <(float4x2 lhs, float4x2 rhs) { return new bool4x2(lhs.c0 < rhs.c0, lhs.c1 < rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator <=(float lhs, float4x2 rhs) { return new bool4x2(lhs <= rhs.c0, lhs <= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator <=(float4x2 lhs, float rhs) { return new bool4x2(lhs.c0 <= rhs, lhs.c1 <= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x2 operator <=(float4x2 lhs, float4x2 rhs) { return new bool4x2(lhs.c0 <= rhs.c0, lhs.c1 <= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator %(float lhs, float4x2 rhs) { return new float4x2(lhs % rhs.c0, lhs % rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator %(float4x2 lhs, float rhs) { return new float4x2(lhs.c0 % rhs, lhs.c1 % rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator %(float4x2 lhs, float4x2 rhs) { return new float4x2(lhs.c0 % rhs.c0, lhs.c1 % rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator *(float lhs, float4x2 rhs) { return new float4x2(lhs * rhs.c0, lhs * rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator *(float4x2 lhs, float rhs) { return new float4x2(lhs.c0 * rhs, lhs.c1 * rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator *(float4x2 lhs, float4x2 rhs) { return new float4x2(lhs.c0 * rhs.c0, lhs.c1 * rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator -(float lhs, float4x2 rhs) { return new float4x2(lhs - rhs.c0, lhs - rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator -(float4x2 lhs, float rhs) { return new float4x2(lhs.c0 - rhs, lhs.c1 - rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator -(float4x2 lhs, float4x2 rhs) { return new float4x2(lhs.c0 - rhs.c0, lhs.c1 - rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator -(float4x2 val) { return new float4x2(-val.c0, -val.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 operator +(float4x2 val) { return val; }

        public unsafe ref float4 this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 2) throw new ArgumentException("index must be between[0...1]");
#endif
                fixed (float4x2* array = &this) { return ref ((float4*)array)[index]; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(float4x2 rhs) => c0.Equals(rhs.c0) && c1.Equals(rhs.c1);

        public override bool Equals(object o) => o is float4x2 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("float4x2({0}f, {1}f,  {2}f, {3}f,  {4}f, {5}f,  {6}f, {7}f)", c0.x, c1.x, c0.y, c1.y, c0.z, c1.z, c0.w, c1.w);
        public string ToString(string format, IFormatProvider formatProvider) => string.Format("float4x2({0}f, {1}f,  {2}f, {3}f,  {4}f, {5}f,  {6}f, {7}f)", c0.x.ToString(format, formatProvider), c1.x.ToString(format, formatProvider), c0.y.ToString(format, formatProvider), c1.y.ToString(format, formatProvider), c0.z.ToString(format, formatProvider), c1.z.ToString(format, formatProvider), c0.w.ToString(format, formatProvider), c1.w.ToString(format, formatProvider));
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 float4x2(bool v) => new float4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 float4x2(double v) => new float4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 float4x2(int v) => new float4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 float4x2(float v) => new float4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 float4x2(float m00, float m01, float m10, float m11, float m20, float m21, float m30, float m31) => new float4x2(m00, m01, m10, m11, m20, m21, m30, m31);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 float4x2(uint v) => new float4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 float4x2(bool4x2 v) => new float4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 float4x2(double4x2 v) => new float4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 float4x2(float4 c0, float4 c1) => new float4x2(c0, c1);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 float4x2(int4x2 v) => new float4x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x2 float4x2(uint4x2 v) => new float4x2(v);
    }
}
