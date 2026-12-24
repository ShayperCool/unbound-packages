// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct float2x2 : IEquatable<float2x2>, IFormattable
    {
        public float2 c0;
        public float2 c1;
        public static readonly float2x2 identity = new float2x2(new float2(1.0f, 0.0f), new float2(0.0f, 1.0f));
        public static readonly float2x2 zero;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x2(bool v)
        {
            this.c0 = new float2(v);
            this.c1 = new float2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x2(double v)
        {
            this.c0 = new float2(v);
            this.c1 = new float2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x2(int v)
        {
            this.c0 = new float2(v);
            this.c1 = new float2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x2(float v)
        {
            this.c0 = new float2(v);
            this.c1 = new float2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x2(float m00, float m01, float m10, float m11)
        {
            this.c0 = new float2(m00, m10);
            this.c1 = new float2(m01, m11);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x2(uint v)
        {
            this.c0 = new float2(v);
            this.c1 = new float2(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x2(bool2x2 v)
        {
            this.c0 = new float2(v.c0);
            this.c1 = new float2(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x2(double2x2 v)
        {
            this.c0 = new float2(v.c0);
            this.c1 = new float2(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x2(float2 c0, float2 c1)
        {
            this.c0 = c0;
            this.c1 = c1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x2(int2x2 v)
        {
            this.c0 = new float2(v.c0);
            this.c1 = new float2(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2x2(uint2x2 v)
        {
            this.c0 = new float2(v.c0);
            this.c1 = new float2(v.c1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator +(float lhs, float2x2 rhs) { return new float2x2(lhs + rhs.c0, lhs + rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator +(float2x2 lhs, float rhs) { return new float2x2(lhs.c0 + rhs, lhs.c1 + rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator +(float2x2 lhs, float2x2 rhs) { return new float2x2(lhs.c0 + rhs.c0, lhs.c1 + rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator --(float2x2 val) { return new float2x2(--val.c0, --val.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator /(float lhs, float2x2 rhs) { return new float2x2(lhs / rhs.c0, lhs / rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator /(float2x2 lhs, float rhs) { return new float2x2(lhs.c0 / rhs, lhs.c1 / rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator /(float2x2 lhs, float2x2 rhs) { return new float2x2(lhs.c0 / rhs.c0, lhs.c1 / rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator ==(float lhs, float2x2 rhs) { return new bool2x2(lhs == rhs.c0, lhs == rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator ==(float2x2 lhs, float rhs) { return new bool2x2(lhs.c0 == rhs, lhs.c1 == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator ==(float2x2 lhs, float2x2 rhs) { return new bool2x2(lhs.c0 == rhs.c0, lhs.c1 == rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float2x2(bool v) => new float2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float2x2(double v) => new float2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float2x2(bool2x2 v) => new float2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float2x2(double2x2 v) => new float2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator >(float lhs, float2x2 rhs) { return new bool2x2(lhs > rhs.c0, lhs > rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator >(float2x2 lhs, float rhs) { return new bool2x2(lhs.c0 > rhs, lhs.c1 > rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator >(float2x2 lhs, float2x2 rhs) { return new bool2x2(lhs.c0 > rhs.c0, lhs.c1 > rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator >=(float lhs, float2x2 rhs) { return new bool2x2(lhs >= rhs.c0, lhs >= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator >=(float2x2 lhs, float rhs) { return new bool2x2(lhs.c0 >= rhs, lhs.c1 >= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator >=(float2x2 lhs, float2x2 rhs) { return new bool2x2(lhs.c0 >= rhs.c0, lhs.c1 >= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float2x2(int v) => new float2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float2x2(float v) => new float2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float2x2(uint v) => new float2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float2x2(int2x2 v) => new float2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float2x2(uint2x2 v) => new float2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator ++(float2x2 val) { return new float2x2(++val.c0, ++val.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator !=(float lhs, float2x2 rhs) { return new bool2x2(lhs != rhs.c0, lhs != rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator !=(float2x2 lhs, float rhs) { return new bool2x2(lhs.c0 != rhs, lhs.c1 != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator !=(float2x2 lhs, float2x2 rhs) { return new bool2x2(lhs.c0 != rhs.c0, lhs.c1 != rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator <(float lhs, float2x2 rhs) { return new bool2x2(lhs < rhs.c0, lhs < rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator <(float2x2 lhs, float rhs) { return new bool2x2(lhs.c0 < rhs, lhs.c1 < rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator <(float2x2 lhs, float2x2 rhs) { return new bool2x2(lhs.c0 < rhs.c0, lhs.c1 < rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator <=(float lhs, float2x2 rhs) { return new bool2x2(lhs <= rhs.c0, lhs <= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator <=(float2x2 lhs, float rhs) { return new bool2x2(lhs.c0 <= rhs, lhs.c1 <= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2x2 operator <=(float2x2 lhs, float2x2 rhs) { return new bool2x2(lhs.c0 <= rhs.c0, lhs.c1 <= rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator %(float lhs, float2x2 rhs) { return new float2x2(lhs % rhs.c0, lhs % rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator %(float2x2 lhs, float rhs) { return new float2x2(lhs.c0 % rhs, lhs.c1 % rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator %(float2x2 lhs, float2x2 rhs) { return new float2x2(lhs.c0 % rhs.c0, lhs.c1 % rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator *(float lhs, float2x2 rhs) { return new float2x2(lhs * rhs.c0, lhs * rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator *(float2x2 lhs, float rhs) { return new float2x2(lhs.c0 * rhs, lhs.c1 * rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator *(float2x2 lhs, float2x2 rhs) { return new float2x2(lhs.c0 * rhs.c0, lhs.c1 * rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator -(float lhs, float2x2 rhs) { return new float2x2(lhs - rhs.c0, lhs - rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator -(float2x2 lhs, float rhs) { return new float2x2(lhs.c0 - rhs, lhs.c1 - rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator -(float2x2 lhs, float2x2 rhs) { return new float2x2(lhs.c0 - rhs.c0, lhs.c1 - rhs.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator -(float2x2 val) { return new float2x2(-val.c0, -val.c1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 operator +(float2x2 val) { return val; }

        public unsafe ref float2 this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 2) throw new ArgumentException("index must be between[0...1]");
#endif
                fixed (float2x2* array = &this) { return ref ((float2*)array)[index]; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(float2x2 rhs) => c0.Equals(rhs.c0) && c1.Equals(rhs.c1);

        public override bool Equals(object o) => o is float2x2 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("float2x2({0}f, {1}f,  {2}f, {3}f)", c0.x, c1.x, c0.y, c1.y);
        public string ToString(string format, IFormatProvider formatProvider) => string.Format("float2x2({0}f, {1}f,  {2}f, {3}f)", c0.x.ToString(format, formatProvider), c1.x.ToString(format, formatProvider), c0.y.ToString(format, formatProvider), c1.y.ToString(format, formatProvider));
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 float2x2(bool v) => new float2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 float2x2(double v) => new float2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 float2x2(int v) => new float2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 float2x2(float v) => new float2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 float2x2(float m00, float m01, float m10, float m11) => new float2x2(m00, m01, m10, m11);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 float2x2(uint v) => new float2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 float2x2(bool2x2 v) => new float2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 float2x2(double2x2 v) => new float2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 float2x2(float2 c0, float2 c1) => new float2x2(c0, c1);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 float2x2(int2x2 v) => new float2x2(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 float2x2(uint2x2 v) => new float2x2(v);
    }
}
