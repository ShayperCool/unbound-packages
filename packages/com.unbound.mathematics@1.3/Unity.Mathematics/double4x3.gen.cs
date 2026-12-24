// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct double4x3 : IEquatable<double4x3>, IFormattable
    {
        public double4 c0;
        public double4 c1;
        public double4 c2;
        public static readonly double4x3 zero;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double4x3(bool v)
        {
            this.c0 = new double4(v);
            this.c1 = new double4(v);
            this.c2 = new double4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double4x3(double v)
        {
            this.c0 = new double4(v);
            this.c1 = new double4(v);
            this.c2 = new double4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double4x3(double m00, double m01, double m02, double m10, double m11, double m12, double m20, double m21, double m22, double m30, double m31, double m32)
        {
            this.c0 = new double4(m00, m10, m20, m30);
            this.c1 = new double4(m01, m11, m21, m31);
            this.c2 = new double4(m02, m12, m22, m32);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double4x3(int v)
        {
            this.c0 = new double4(v);
            this.c1 = new double4(v);
            this.c2 = new double4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double4x3(float v)
        {
            this.c0 = new double4(v);
            this.c1 = new double4(v);
            this.c2 = new double4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double4x3(uint v)
        {
            this.c0 = new double4(v);
            this.c1 = new double4(v);
            this.c2 = new double4(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double4x3(bool4x3 v)
        {
            this.c0 = new double4(v.c0);
            this.c1 = new double4(v.c1);
            this.c2 = new double4(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double4x3(double4 c0, double4 c1, double4 c2)
        {
            this.c0 = c0;
            this.c1 = c1;
            this.c2 = c2;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double4x3(float4x3 v)
        {
            this.c0 = new double4(v.c0);
            this.c1 = new double4(v.c1);
            this.c2 = new double4(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double4x3(int4x3 v)
        {
            this.c0 = new double4(v.c0);
            this.c1 = new double4(v.c1);
            this.c2 = new double4(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double4x3(uint4x3 v)
        {
            this.c0 = new double4(v.c0);
            this.c1 = new double4(v.c1);
            this.c2 = new double4(v.c2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator +(double lhs, double4x3 rhs) { return new double4x3(lhs + rhs.c0, lhs + rhs.c1, lhs + rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator +(double4x3 lhs, double rhs) { return new double4x3(lhs.c0 + rhs, lhs.c1 + rhs, lhs.c2 + rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator +(double4x3 lhs, double4x3 rhs) { return new double4x3(lhs.c0 + rhs.c0, lhs.c1 + rhs.c1, lhs.c2 + rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator --(double4x3 val) { return new double4x3(--val.c0, --val.c1, --val.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator /(double lhs, double4x3 rhs) { return new double4x3(lhs / rhs.c0, lhs / rhs.c1, lhs / rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator /(double4x3 lhs, double rhs) { return new double4x3(lhs.c0 / rhs, lhs.c1 / rhs, lhs.c2 / rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator /(double4x3 lhs, double4x3 rhs) { return new double4x3(lhs.c0 / rhs.c0, lhs.c1 / rhs.c1, lhs.c2 / rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator ==(double lhs, double4x3 rhs) { return new bool4x3(lhs == rhs.c0, lhs == rhs.c1, lhs == rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator ==(double4x3 lhs, double rhs) { return new bool4x3(lhs.c0 == rhs, lhs.c1 == rhs, lhs.c2 == rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator ==(double4x3 lhs, double4x3 rhs) { return new bool4x3(lhs.c0 == rhs.c0, lhs.c1 == rhs.c1, lhs.c2 == rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator double4x3(bool v) => new double4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator double4x3(bool4x3 v) => new double4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator >(double lhs, double4x3 rhs) { return new bool4x3(lhs > rhs.c0, lhs > rhs.c1, lhs > rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator >(double4x3 lhs, double rhs) { return new bool4x3(lhs.c0 > rhs, lhs.c1 > rhs, lhs.c2 > rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator >(double4x3 lhs, double4x3 rhs) { return new bool4x3(lhs.c0 > rhs.c0, lhs.c1 > rhs.c1, lhs.c2 > rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator >=(double lhs, double4x3 rhs) { return new bool4x3(lhs >= rhs.c0, lhs >= rhs.c1, lhs >= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator >=(double4x3 lhs, double rhs) { return new bool4x3(lhs.c0 >= rhs, lhs.c1 >= rhs, lhs.c2 >= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator >=(double4x3 lhs, double4x3 rhs) { return new bool4x3(lhs.c0 >= rhs.c0, lhs.c1 >= rhs.c1, lhs.c2 >= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double4x3(double v) => new double4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double4x3(int v) => new double4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double4x3(float v) => new double4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double4x3(uint v) => new double4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double4x3(float4x3 v) => new double4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double4x3(int4x3 v) => new double4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double4x3(uint4x3 v) => new double4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator ++(double4x3 val) { return new double4x3(++val.c0, ++val.c1, ++val.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator !=(double lhs, double4x3 rhs) { return new bool4x3(lhs != rhs.c0, lhs != rhs.c1, lhs != rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator !=(double4x3 lhs, double rhs) { return new bool4x3(lhs.c0 != rhs, lhs.c1 != rhs, lhs.c2 != rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator !=(double4x3 lhs, double4x3 rhs) { return new bool4x3(lhs.c0 != rhs.c0, lhs.c1 != rhs.c1, lhs.c2 != rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator <(double lhs, double4x3 rhs) { return new bool4x3(lhs < rhs.c0, lhs < rhs.c1, lhs < rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator <(double4x3 lhs, double rhs) { return new bool4x3(lhs.c0 < rhs, lhs.c1 < rhs, lhs.c2 < rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator <(double4x3 lhs, double4x3 rhs) { return new bool4x3(lhs.c0 < rhs.c0, lhs.c1 < rhs.c1, lhs.c2 < rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator <=(double lhs, double4x3 rhs) { return new bool4x3(lhs <= rhs.c0, lhs <= rhs.c1, lhs <= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator <=(double4x3 lhs, double rhs) { return new bool4x3(lhs.c0 <= rhs, lhs.c1 <= rhs, lhs.c2 <= rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4x3 operator <=(double4x3 lhs, double4x3 rhs) { return new bool4x3(lhs.c0 <= rhs.c0, lhs.c1 <= rhs.c1, lhs.c2 <= rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator %(double lhs, double4x3 rhs) { return new double4x3(lhs % rhs.c0, lhs % rhs.c1, lhs % rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator %(double4x3 lhs, double rhs) { return new double4x3(lhs.c0 % rhs, lhs.c1 % rhs, lhs.c2 % rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator %(double4x3 lhs, double4x3 rhs) { return new double4x3(lhs.c0 % rhs.c0, lhs.c1 % rhs.c1, lhs.c2 % rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator *(double lhs, double4x3 rhs) { return new double4x3(lhs * rhs.c0, lhs * rhs.c1, lhs * rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator *(double4x3 lhs, double rhs) { return new double4x3(lhs.c0 * rhs, lhs.c1 * rhs, lhs.c2 * rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator *(double4x3 lhs, double4x3 rhs) { return new double4x3(lhs.c0 * rhs.c0, lhs.c1 * rhs.c1, lhs.c2 * rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator -(double lhs, double4x3 rhs) { return new double4x3(lhs - rhs.c0, lhs - rhs.c1, lhs - rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator -(double4x3 lhs, double rhs) { return new double4x3(lhs.c0 - rhs, lhs.c1 - rhs, lhs.c2 - rhs); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator -(double4x3 lhs, double4x3 rhs) { return new double4x3(lhs.c0 - rhs.c0, lhs.c1 - rhs.c1, lhs.c2 - rhs.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator -(double4x3 val) { return new double4x3(-val.c0, -val.c1, -val.c2); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 operator +(double4x3 val) { return val; }

        public unsafe ref double4 this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if ((uint)index >= 3) throw new ArgumentException("index must be between[0...2]");
#endif
                fixed (double4x3* array = &this) { return ref ((double4*)array)[index]; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(double4x3 rhs) => c0.Equals(rhs.c0) && c1.Equals(rhs.c1) && c2.Equals(rhs.c2);

        public override bool Equals(object o) => o is double4x3 converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("double4x3({0}, {1}, {2},  {3}, {4}, {5},  {6}, {7}, {8},  {9}, {10}, {11})", c0.x, c1.x, c2.x, c0.y, c1.y, c2.y, c0.z, c1.z, c2.z, c0.w, c1.w, c2.w);
        public string ToString(string format, IFormatProvider formatProvider) => string.Format("double4x3({0}, {1}, {2},  {3}, {4}, {5},  {6}, {7}, {8},  {9}, {10}, {11})", c0.x.ToString(format, formatProvider), c1.x.ToString(format, formatProvider), c2.x.ToString(format, formatProvider), c0.y.ToString(format, formatProvider), c1.y.ToString(format, formatProvider), c2.y.ToString(format, formatProvider), c0.z.ToString(format, formatProvider), c1.z.ToString(format, formatProvider), c2.z.ToString(format, formatProvider), c0.w.ToString(format, formatProvider), c1.w.ToString(format, formatProvider), c2.w.ToString(format, formatProvider));
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 double4x3(bool v) => new double4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 double4x3(double v) => new double4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 double4x3(double m00, double m01, double m02, double m10, double m11, double m12, double m20, double m21, double m22, double m30, double m31, double m32) => new double4x3(m00, m01, m02, m10, m11, m12, m20, m21, m22, m30, m31, m32);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 double4x3(int v) => new double4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 double4x3(float v) => new double4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 double4x3(uint v) => new double4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 double4x3(bool4x3 v) => new double4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 double4x3(double4 c0, double4 c1, double4 c2) => new double4x3(c0, c1, c2);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 double4x3(float4x3 v) => new double4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 double4x3(int4x3 v) => new double4x3(v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x3 double4x3(uint4x3 v) => new double4x3(v);
    }
}
