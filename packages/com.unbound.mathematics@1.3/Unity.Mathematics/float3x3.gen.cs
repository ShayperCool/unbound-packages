// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct float3x3 : IEquatable<float3x3>, IFormattable
    {
        public float3 c0;
        public float3 c1;
        public float3 c2;
        public static readonly float3x3 identity = new float3x3(new float3(1.0f, 0.0f, 0.0f), new float3(0.0f, 1.0f, 0.0f), new float3(0.0f, 0.0f, 1.0f));
        public static readonly float3x3 zero;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float3x3(bool v)
        {
            this.c0 = new float3(v);
            this.c1 = new float3(v);
            this.c2 = new float3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float3x3(double v)
        {
            this.c0 = new float3(v);
            this.c1 = new float3(v);
            this.c2 = new float3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float3x3(int v)
        {
            this.c0 = new float3(v);
            this.c1 = new float3(v);
            this.c2 = new float3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float3x3(float v)
        {
            this.c0 = new float3(v);
            this.c1 = new float3(v);
            this.c2 = new float3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float3x3(float m00, float m01, float m02, float m10, float m11, float m12, float m20, float m21, float m22)
        {
            this.c0 = new float3(m00, m10, m20);
            this.c1 = new float3(m01, m11, m21);
            this.c2 = new float3(m02, m12, m22);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float3x3(uint v)
        {
            this.c0 = new float3(v);
            this.c1 = new float3(v);
            this.c2 = new float3(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float3x3(bool3x3 v)
        {
            this.c0 = new float3(v.c0);
            this.c1 = new float3(v.c1);
            this.c2 = new float3(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float3x3(double3x3 v)
        {
            this.c0 = new float3(v.c0);
            this.c1 = new float3(v.c1);
            this.c2 = new float3(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float3x3(float3 c0, float3 c1, float3 c2)
        {
            this.c0 = c0;
            this.c1 = c1;
            this.c2 = c2;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float3x3(int3x3 v)
        {
            this.c0 = new float3(v.c0);
            this.c1 = new float3(v.c1);
            this.c2 = new float3(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float3x3(uint3x3 v)
        {
            this.c0 = new float3(v.c0);
            this.c1 = new float3(v.c1);
            this.c2 = new float3(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator +(float lhs, float3x3 rhs) { return new float3x3(lhs + rhs.c0, lhs + rhs.c1, lhs + rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator +(float3x3 lhs, float rhs) { return new float3x3(lhs.c0 + rhs, lhs.c1 + rhs, lhs.c2 + rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator +(float3x3 lhs, float3x3 rhs) { return new float3x3(lhs.c0 + rhs.c0, lhs.c1 + rhs.c1, lhs.c2 + rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator --(float3x3 val) { return new float3x3(--val.c0, --val.c1, --val.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator /(float lhs, float3x3 rhs) { return new float3x3(lhs / rhs.c0, lhs / rhs.c1, lhs / rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator /(float3x3 lhs, float rhs) { return new float3x3(lhs.c0 / rhs, lhs.c1 / rhs, lhs.c2 / rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator /(float3x3 lhs, float3x3 rhs) { return new float3x3(lhs.c0 / rhs.c0, lhs.c1 / rhs.c1, lhs.c2 / rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator ==(float lhs, float3x3 rhs) { return new bool3x3(lhs == rhs.c0, lhs == rhs.c1, lhs == rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator ==(float3x3 lhs, float rhs) { return new bool3x3(lhs.c0 == rhs, lhs.c1 == rhs, lhs.c2 == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator ==(float3x3 lhs, float3x3 rhs) { return new bool3x3(lhs.c0 == rhs.c0, lhs.c1 == rhs.c1, lhs.c2 == rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float3x3(bool v) => new float3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float3x3(double v) => new float3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float3x3(bool3x3 v) => new float3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float3x3(double3x3 v) => new float3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator >(float lhs, float3x3 rhs) { return new bool3x3(lhs > rhs.c0, lhs > rhs.c1, lhs > rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator >(float3x3 lhs, float rhs) { return new bool3x3(lhs.c0 > rhs, lhs.c1 > rhs, lhs.c2 > rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator >(float3x3 lhs, float3x3 rhs) { return new bool3x3(lhs.c0 > rhs.c0, lhs.c1 > rhs.c1, lhs.c2 > rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator >=(float lhs, float3x3 rhs) { return new bool3x3(lhs >= rhs.c0, lhs >= rhs.c1, lhs >= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator >=(float3x3 lhs, float rhs) { return new bool3x3(lhs.c0 >= rhs, lhs.c1 >= rhs, lhs.c2 >= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator >=(float3x3 lhs, float3x3 rhs) { return new bool3x3(lhs.c0 >= rhs.c0, lhs.c1 >= rhs.c1, lhs.c2 >= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float3x3(int v) => new float3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float3x3(float v) => new float3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float3x3(uint v) => new float3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float3x3(int3x3 v) => new float3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float3x3(uint3x3 v) => new float3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator ++(float3x3 val) { return new float3x3(++val.c0, ++val.c1, ++val.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator !=(float lhs, float3x3 rhs) { return new bool3x3(lhs != rhs.c0, lhs != rhs.c1, lhs != rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator !=(float3x3 lhs, float rhs) { return new bool3x3(lhs.c0 != rhs, lhs.c1 != rhs, lhs.c2 != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator !=(float3x3 lhs, float3x3 rhs) { return new bool3x3(lhs.c0 != rhs.c0, lhs.c1 != rhs.c1, lhs.c2 != rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator <(float lhs, float3x3 rhs) { return new bool3x3(lhs < rhs.c0, lhs < rhs.c1, lhs < rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator <(float3x3 lhs, float rhs) { return new bool3x3(lhs.c0 < rhs, lhs.c1 < rhs, lhs.c2 < rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator <(float3x3 lhs, float3x3 rhs) { return new bool3x3(lhs.c0 < rhs.c0, lhs.c1 < rhs.c1, lhs.c2 < rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator <=(float lhs, float3x3 rhs) { return new bool3x3(lhs <= rhs.c0, lhs <= rhs.c1, lhs <= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator <=(float3x3 lhs, float rhs) { return new bool3x3(lhs.c0 <= rhs, lhs.c1 <= rhs, lhs.c2 <= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3x3 operator <=(float3x3 lhs, float3x3 rhs) { return new bool3x3(lhs.c0 <= rhs.c0, lhs.c1 <= rhs.c1, lhs.c2 <= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator %(float lhs, float3x3 rhs) { return new float3x3(lhs % rhs.c0, lhs % rhs.c1, lhs % rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator %(float3x3 lhs, float rhs) { return new float3x3(lhs.c0 % rhs, lhs.c1 % rhs, lhs.c2 % rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator %(float3x3 lhs, float3x3 rhs) { return new float3x3(lhs.c0 % rhs.c0, lhs.c1 % rhs.c1, lhs.c2 % rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator *(float lhs, float3x3 rhs) { return new float3x3(lhs * rhs.c0, lhs * rhs.c1, lhs * rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator *(float3x3 lhs, float rhs) { return new float3x3(lhs.c0 * rhs, lhs.c1 * rhs, lhs.c2 * rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator *(float3x3 lhs, float3x3 rhs) { return new float3x3(lhs.c0 * rhs.c0, lhs.c1 * rhs.c1, lhs.c2 * rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator -(float lhs, float3x3 rhs) { return new float3x3(lhs - rhs.c0, lhs - rhs.c1, lhs - rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator -(float3x3 lhs, float rhs) { return new float3x3(lhs.c0 - rhs, lhs.c1 - rhs, lhs.c2 - rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator -(float3x3 lhs, float3x3 rhs) { return new float3x3(lhs.c0 - rhs.c0, lhs.c1 - rhs.c1, lhs.c2 - rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator -(float3x3 val) { return new float3x3(-val.c0, -val.c1, -val.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 operator +(float3x3 val) { return val; }

        public unsafe ref float3 this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 3) throw new ArgumentException("index must be between[0...2]");
#endif
                fixed (float3x3* array = &this) { return ref ((float3*)array)[index]; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(float3x3 rhs) => c0.Equals(rhs.c0) && c1.Equals(rhs.c1) && c2.Equals(rhs.c2);

        public override bool Equals(object o) => o is float3x3 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("float3x3({0}f, {1}f, {2}f,  {3}f, {4}f, {5}f,  {6}f, {7}f, {8}f)", c0.x, c1.x, c2.x, c0.y, c1.y, c2.y, c0.z, c1.z, c2.z);
        public string ToString(string format, IFormatProvider formatProvider) => string.Format("float3x3({0}f, {1}f, {2}f,  {3}f, {4}f, {5}f,  {6}f, {7}f, {8}f)", c0.x.ToString(format, formatProvider), c1.x.ToString(format, formatProvider), c2.x.ToString(format, formatProvider), c0.y.ToString(format, formatProvider), c1.y.ToString(format, formatProvider), c2.y.ToString(format, formatProvider), c0.z.ToString(format, formatProvider), c1.z.ToString(format, formatProvider), c2.z.ToString(format, formatProvider));
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 float3x3(bool v) => new float3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 float3x3(double v) => new float3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 float3x3(int v) => new float3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 float3x3(float v) => new float3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 float3x3(float m00, float m01, float m02, float m10, float m11, float m12, float m20, float m21, float m22) => new float3x3(m00, m01, m02, m10, m11, m12, m20, m21, m22);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 float3x3(uint v) => new float3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 float3x3(bool3x3 v) => new float3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 float3x3(double3x3 v) => new float3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 float3x3(float3 c0, float3 c1, float3 c2) => new float3x3(c0, c1, c2);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 float3x3(int3x3 v) => new float3x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 float3x3(uint3x3 v) => new float3x3(v);
    }
}
