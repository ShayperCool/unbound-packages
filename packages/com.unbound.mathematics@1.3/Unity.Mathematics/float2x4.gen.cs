// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct float2x4 : IEquatable<float2x4>, IFormattable
    {
        public float2 c0;
        public float2 c1;
        public float2 c2;
        public float2 c3;
        public static readonly float2x4 zero;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x4(bool v)
        {
            this.c0 = new float2(v);
            this.c1 = new float2(v);
            this.c2 = new float2(v);
            this.c3 = new float2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x4(double v)
        {
            this.c0 = new float2(v);
            this.c1 = new float2(v);
            this.c2 = new float2(v);
            this.c3 = new float2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x4(int v)
        {
            this.c0 = new float2(v);
            this.c1 = new float2(v);
            this.c2 = new float2(v);
            this.c3 = new float2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x4(float v)
        {
            this.c0 = new float2(v);
            this.c1 = new float2(v);
            this.c2 = new float2(v);
            this.c3 = new float2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x4(float m00, float m01, float m02, float m03, float m10, float m11, float m12, float m13)
        {
            this.c0 = new float2(m00, m10);
            this.c1 = new float2(m01, m11);
            this.c2 = new float2(m02, m12);
            this.c3 = new float2(m03, m13);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x4(uint v)
        {
            this.c0 = new float2(v);
            this.c1 = new float2(v);
            this.c2 = new float2(v);
            this.c3 = new float2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x4(bool2x4 v)
        {
            this.c0 = new float2(v.c0);
            this.c1 = new float2(v.c1);
            this.c2 = new float2(v.c2);
            this.c3 = new float2(v.c3);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x4(double2x4 v)
        {
            this.c0 = new float2(v.c0);
            this.c1 = new float2(v.c1);
            this.c2 = new float2(v.c2);
            this.c3 = new float2(v.c3);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x4(float2 c0, float2 c1, float2 c2, float2 c3)
        {
            this.c0 = c0;
            this.c1 = c1;
            this.c2 = c2;
            this.c3 = c3;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x4(int2x4 v)
        {
            this.c0 = new float2(v.c0);
            this.c1 = new float2(v.c1);
            this.c2 = new float2(v.c2);
            this.c3 = new float2(v.c3);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x4(uint2x4 v)
        {
            this.c0 = new float2(v.c0);
            this.c1 = new float2(v.c1);
            this.c2 = new float2(v.c2);
            this.c3 = new float2(v.c3);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator +(float lhs, float2x4 rhs) { return new float2x4(lhs + rhs.c0, lhs + rhs.c1, lhs + rhs.c2, lhs + rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator +(float2x4 lhs, float rhs) { return new float2x4(lhs.c0 + rhs, lhs.c1 + rhs, lhs.c2 + rhs, lhs.c3 + rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator +(float2x4 lhs, float2x4 rhs) { return new float2x4(lhs.c0 + rhs.c0, lhs.c1 + rhs.c1, lhs.c2 + rhs.c2, lhs.c3 + rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator --(float2x4 val) { return new float2x4(--val.c0, --val.c1, --val.c2, --val.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator /(float lhs, float2x4 rhs) { return new float2x4(lhs / rhs.c0, lhs / rhs.c1, lhs / rhs.c2, lhs / rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator /(float2x4 lhs, float rhs) { return new float2x4(lhs.c0 / rhs, lhs.c1 / rhs, lhs.c2 / rhs, lhs.c3 / rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator /(float2x4 lhs, float2x4 rhs) { return new float2x4(lhs.c0 / rhs.c0, lhs.c1 / rhs.c1, lhs.c2 / rhs.c2, lhs.c3 / rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x4 operator ==(float lhs, float2x4 rhs) { return new bool2x4(lhs == rhs.c0, lhs == rhs.c1, lhs == rhs.c2, lhs == rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x4 operator ==(float2x4 lhs, float rhs) { return new bool2x4(lhs.c0 == rhs, lhs.c1 == rhs, lhs.c2 == rhs, lhs.c3 == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x4 operator ==(float2x4 lhs, float2x4 rhs) { return new bool2x4(lhs.c0 == rhs.c0, lhs.c1 == rhs.c1, lhs.c2 == rhs.c2, lhs.c3 == rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float2x4(bool v) => new float2x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float2x4(double v) => new float2x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float2x4(bool2x4 v) => new float2x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float2x4(double2x4 v) => new float2x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x4 operator >(float lhs, float2x4 rhs) { return new bool2x4(lhs > rhs.c0, lhs > rhs.c1, lhs > rhs.c2, lhs > rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x4 operator >(float2x4 lhs, float rhs) { return new bool2x4(lhs.c0 > rhs, lhs.c1 > rhs, lhs.c2 > rhs, lhs.c3 > rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x4 operator >(float2x4 lhs, float2x4 rhs) { return new bool2x4(lhs.c0 > rhs.c0, lhs.c1 > rhs.c1, lhs.c2 > rhs.c2, lhs.c3 > rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x4 operator >=(float lhs, float2x4 rhs) { return new bool2x4(lhs >= rhs.c0, lhs >= rhs.c1, lhs >= rhs.c2, lhs >= rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x4 operator >=(float2x4 lhs, float rhs) { return new bool2x4(lhs.c0 >= rhs, lhs.c1 >= rhs, lhs.c2 >= rhs, lhs.c3 >= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x4 operator >=(float2x4 lhs, float2x4 rhs) { return new bool2x4(lhs.c0 >= rhs.c0, lhs.c1 >= rhs.c1, lhs.c2 >= rhs.c2, lhs.c3 >= rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float2x4(int v) => new float2x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float2x4(float v) => new float2x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float2x4(uint v) => new float2x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float2x4(int2x4 v) => new float2x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float2x4(uint2x4 v) => new float2x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator ++(float2x4 val) { return new float2x4(++val.c0, ++val.c1, ++val.c2, ++val.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x4 operator !=(float lhs, float2x4 rhs) { return new bool2x4(lhs != rhs.c0, lhs != rhs.c1, lhs != rhs.c2, lhs != rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x4 operator !=(float2x4 lhs, float rhs) { return new bool2x4(lhs.c0 != rhs, lhs.c1 != rhs, lhs.c2 != rhs, lhs.c3 != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x4 operator !=(float2x4 lhs, float2x4 rhs) { return new bool2x4(lhs.c0 != rhs.c0, lhs.c1 != rhs.c1, lhs.c2 != rhs.c2, lhs.c3 != rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x4 operator <(float lhs, float2x4 rhs) { return new bool2x4(lhs < rhs.c0, lhs < rhs.c1, lhs < rhs.c2, lhs < rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x4 operator <(float2x4 lhs, float rhs) { return new bool2x4(lhs.c0 < rhs, lhs.c1 < rhs, lhs.c2 < rhs, lhs.c3 < rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x4 operator <(float2x4 lhs, float2x4 rhs) { return new bool2x4(lhs.c0 < rhs.c0, lhs.c1 < rhs.c1, lhs.c2 < rhs.c2, lhs.c3 < rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x4 operator <=(float lhs, float2x4 rhs) { return new bool2x4(lhs <= rhs.c0, lhs <= rhs.c1, lhs <= rhs.c2, lhs <= rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x4 operator <=(float2x4 lhs, float rhs) { return new bool2x4(lhs.c0 <= rhs, lhs.c1 <= rhs, lhs.c2 <= rhs, lhs.c3 <= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x4 operator <=(float2x4 lhs, float2x4 rhs) { return new bool2x4(lhs.c0 <= rhs.c0, lhs.c1 <= rhs.c1, lhs.c2 <= rhs.c2, lhs.c3 <= rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator %(float lhs, float2x4 rhs) { return new float2x4(lhs % rhs.c0, lhs % rhs.c1, lhs % rhs.c2, lhs % rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator %(float2x4 lhs, float rhs) { return new float2x4(lhs.c0 % rhs, lhs.c1 % rhs, lhs.c2 % rhs, lhs.c3 % rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator %(float2x4 lhs, float2x4 rhs) { return new float2x4(lhs.c0 % rhs.c0, lhs.c1 % rhs.c1, lhs.c2 % rhs.c2, lhs.c3 % rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator *(float lhs, float2x4 rhs) { return new float2x4(lhs * rhs.c0, lhs * rhs.c1, lhs * rhs.c2, lhs * rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator *(float2x4 lhs, float rhs) { return new float2x4(lhs.c0 * rhs, lhs.c1 * rhs, lhs.c2 * rhs, lhs.c3 * rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator *(float2x4 lhs, float2x4 rhs) { return new float2x4(lhs.c0 * rhs.c0, lhs.c1 * rhs.c1, lhs.c2 * rhs.c2, lhs.c3 * rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator -(float lhs, float2x4 rhs) { return new float2x4(lhs - rhs.c0, lhs - rhs.c1, lhs - rhs.c2, lhs - rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator -(float2x4 lhs, float rhs) { return new float2x4(lhs.c0 - rhs, lhs.c1 - rhs, lhs.c2 - rhs, lhs.c3 - rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator -(float2x4 lhs, float2x4 rhs) { return new float2x4(lhs.c0 - rhs.c0, lhs.c1 - rhs.c1, lhs.c2 - rhs.c2, lhs.c3 - rhs.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator -(float2x4 val) { return new float2x4(-val.c0, -val.c1, -val.c2, -val.c3); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 operator +(float2x4 val) { return val; }

        public unsafe ref float2 this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 4) throw new ArgumentException("index must be between[0...3]");
#endif
                fixed (float2x4* array = &this) { return ref ((float2*)array)[index]; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(float2x4 rhs) => c0.Equals(rhs.c0) && c1.Equals(rhs.c1) && c2.Equals(rhs.c2) && c3.Equals(rhs.c3);

        public override bool Equals(object o) => o is float2x4 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("float2x4({0}f, {1}f, {2}f, {3}f,  {4}f, {5}f, {6}f, {7}f)", c0.x, c1.x, c2.x, c3.x, c0.y, c1.y, c2.y, c3.y);
        public string ToString(string format, IFormatProvider formatProvider) => string.Format("float2x4({0}f, {1}f, {2}f, {3}f,  {4}f, {5}f, {6}f, {7}f)", c0.x.ToString(format, formatProvider), c1.x.ToString(format, formatProvider), c2.x.ToString(format, formatProvider), c3.x.ToString(format, formatProvider), c0.y.ToString(format, formatProvider), c1.y.ToString(format, formatProvider), c2.y.ToString(format, formatProvider), c3.y.ToString(format, formatProvider));
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 float2x4(bool v) => new float2x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 float2x4(double v) => new float2x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 float2x4(int v) => new float2x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 float2x4(float v) => new float2x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 float2x4(float m00, float m01, float m02, float m03, float m10, float m11, float m12, float m13) => new float2x4(m00, m01, m02, m03, m10, m11, m12, m13);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 float2x4(uint v) => new float2x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 float2x4(bool2x4 v) => new float2x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 float2x4(double2x4 v) => new float2x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 float2x4(float2 c0, float2 c1, float2 c2, float2 c3) => new float2x4(c0, c1, c2, c3);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 float2x4(int2x4 v) => new float2x4(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x4 float2x4(uint2x4 v) => new float2x4(v);
    }
}
