// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public struct half : IEquatable<half>, IFormattable
    {
        public ushort value;
        public static readonly half zero = new half();

        public static float MaxValue => 65504.0f;
        public static float MinValue => -65504.0f;
        public static half MaxValueAsHalf => new half { value = 0x7BFF };
        public static half MinValueAsHalf => new half { value = 0xFBFF };

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half(half x)
        {
            value = x.value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half(float v)
        {
            value = (ushort)math.f32tof16(v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public half(double v)
        {
            value = (ushort)math.f32tof16((float)v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator half(float v) => new half(v);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator half(double v) => new half(v);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float(half d) => math.f16tof32(d.value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double(half d) => math.f16tof32(d.value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(half lhs, half rhs) => lhs.value == rhs.value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(half lhs, half rhs) => lhs.value != rhs.value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(half rhs) => value == rhs.value;

        public override bool Equals(object o) => o is half converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => value.GetHashCode();

        public override string ToString() => math.f16tof32(value).ToString();

        public string ToString(string format, IFormatProvider formatProvider) => math.f16tof32(value).ToString(format, formatProvider);
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half half(half x) => new half(x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half half(float v) => new half(v);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static half half(double v) => new half(v);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(half v) => fold_to_uint((uint)v.value * 0x745ED837u + 0x816EFB5Du);

        /// <summary>IEEE-754 binary32 to binary16 conversion (round-to-nearest-even).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint f32tof16(float x)
        {
            uint bits = asuint(x);
            uint sign = (bits >> 16) & 0x8000u;
            uint absBits = bits & 0x7FFFFFFFu;

            // Inf or NaN
            if (absBits >= 0x7F800000u)
            {
                if (absBits > 0x7F800000u)
                {
                    // Quiet NaN preserving payload bits
                    uint nanPayload = (absBits >> 13) & 0x03FFu;
                    return sign | 0x7E00u | (nanPayload != 0u ? nanPayload : 1u);
                }
                return sign | 0x7C00u;
            }

            // Overflow beyond max finite half (65504 -> threshold 65520 = 0x477FF000)
            if (absBits >= 0x47800000u)
            {
                return sign | 0x7C00u;
            }

            // Subnormal or underflow to zero (< 2^-14 = 0x38800000)
            if (absBits < 0x38800000u)
            {
                if (absBits < 0x33000000u)
                {
                    return sign;
                }
                int shift = 113 - (int)(absBits >> 23);
                uint mant = (absBits & 0x007FFFFFu) | 0x00800000u;
                // Round to nearest even
                uint halfBit = 1u << (shift + 12);
                uint rounded = mant + (halfBit - 1u) + ((mant >> (shift + 13)) & 1u);
                return sign | (rounded >> (shift + 13));
            }

            // Normalized binary16
            uint exp16 = ((absBits >> 23) - 112u) << 10;
            uint frac = absBits & 0x007FFFFFu;
            uint lsb = (frac >> 13) & 1u;
            uint roundingBias = 0x00000FFFu + lsb;
            uint packed = exp16 + ((frac + roundingBias) >> 13);
            return sign | packed;
        }

        /// <summary>IEEE-754 binary16 to binary32 conversion.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float f16tof32(uint x)
        {
            uint h = x & 0xFFFFu;
            uint sign = (h & 0x8000u) << 16;
            uint exp = (h >> 10) & 0x1Fu;
            uint mant = h & 0x03FFu;

            if (exp == 0u)
            {
                if (mant == 0u)
                {
                    return asfloat(sign);
                }
                // Subnormal binary16 -> normalize into binary32
                uint e = 113u;
                while ((mant & 0x0400u) == 0u)
                {
                    mant <<= 1;
                    e--;
                }
                mant &= 0x03FFu;
                return asfloat(sign | (e << 23) | (mant << 13));
            }

            if (exp == 31u)
            {
                if (mant == 0u)
                {
                    return asfloat(sign | 0x7F800000u);
                }
                return asfloat(sign | 0x7FC00000u | (mant << 13));
            }

            return asfloat(sign | ((exp + 112u) << 23) | (mant << 13));
        }
    }
}
