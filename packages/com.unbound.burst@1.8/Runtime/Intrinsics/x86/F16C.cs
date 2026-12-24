// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Runtime.CompilerServices;

namespace Unity.Burst.Intrinsics
{
    public static unsafe partial class X86
    {
        public static class F16C
        {
            public static bool IsF16CSupported => false;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private static float HalfBitsToFloat(ushort h)
            {
                uint sign = (uint)(h & 0x8000) << 16;
                uint exp = (uint)(h >> 10) & 0x1Fu;
                uint mant = (uint)(h & 0x03FF);
                uint fBits;

                if (exp == 0u)
                {
                    if (mant == 0u)
                    {
                        fBits = sign;
                    }
                    else
                    {
                        exp = 127u - 14u;
                        while ((mant & 0x0400u) == 0u)
                        {
                            mant <<= 1;
                            exp--;
                        }
                        mant &= 0x03FFu;
                        fBits = sign | (exp << 23) | (mant << 13);
                    }
                }
                else if (exp == 31u)
                {
                    fBits = sign | 0x7F800000u | (mant << 13);
                    if (mant != 0u) fBits |= 0x00400000u; // quiet NaN
                }
                else
                {
                    fBits = sign | ((exp + (127u - 15u)) << 23) | (mant << 13);
                }

                return *(float*)&fBits;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private static ushort FloatToHalfBits(float f, int rounding)
            {
                uint fBits = *(uint*)&f;
                uint sign = (fBits >> 16) & 0x8000u;
                int exp = (int)((fBits >> 23) & 0xFFu) - 127;
                uint mant = fBits & 0x007FFFFFu;
                int mode = (rounding & 4) != 0 ? ((int)(MXCSR & MXCSRBits.RoundingControlMask) >> 13) : (rounding & 3);

                if (exp == 128) // Inf or NaN
                {
                    if (mant == 0u) return (ushort)(sign | 0x7C00u);
                    return (ushort)(sign | 0x7E00u | (mant >> 13));
                }

                bool isNeg = sign != 0u;
                int hExp = exp + 15;

                if (hExp >= 31) // Overflow
                {
                    bool maxFinite = (mode == 3) || (mode == 1 && !isNeg) || (mode == 2 && isNeg);
                    return (ushort)(sign | (maxFinite ? 0x7BFFu : 0x7C00u));
                }

                uint shiftedMant;
                uint rem;
                uint halfBit;
                if (hExp <= 0)
                {
                    if (hExp < -10)
                    {
                        bool roundUp = (mant != 0u || exp != -127) && ((mode == 1 && isNeg) || (mode == 2 && !isNeg));
                        return (ushort)(sign | (roundUp ? 1u : 0u));
                    }
                    uint fullMant = mant | 0x00800000u;
                    int shift = 14 - hExp;
                    shiftedMant = fullMant >> shift;
                    uint mask = (1u << shift) - 1u;
                    rem = fullMant & mask;
                    halfBit = 1u << (shift - 1);
                    hExp = 0;
                }
                else
                {
                    shiftedMant = mant >> 13;
                    rem = mant & 0x1FFFu;
                    halfBit = 0x1000u;
                }

                bool inc = false;
                if (rem != 0u)
                {
                    if (mode == 0) inc = rem > halfBit || (rem == halfBit && (shiftedMant & 1u) != 0u);
                    else if (mode == 1) inc = isNeg;
                    else if (mode == 2) inc = !isNeg;
                }

                uint result = sign | ((uint)hExp << 10) | shiftedMant;
                if (inc) result++;
                return (ushort)result;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtph_ps(v128 a)
            {
                return new v128(
                    HalfBitsToFloat(a.UShort0),
                    HalfBitsToFloat(a.UShort1),
                    HalfBitsToFloat(a.UShort2),
                    HalfBitsToFloat(a.UShort3));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtps_ph(v128 a, int rounding)
            {
                return new v128(
                    FloatToHalfBits(a.Float0, rounding),
                    FloatToHalfBits(a.Float1, rounding),
                    FloatToHalfBits(a.Float2, rounding),
                    FloatToHalfBits(a.Float3, rounding),
                    0, 0, 0, 0);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cvtph_ps(v128 a)
            {
                return new v256(
                    HalfBitsToFloat(a.UShort0),
                    HalfBitsToFloat(a.UShort1),
                    HalfBitsToFloat(a.UShort2),
                    HalfBitsToFloat(a.UShort3),
                    HalfBitsToFloat(a.UShort4),
                    HalfBitsToFloat(a.UShort5),
                    HalfBitsToFloat(a.UShort6),
                    HalfBitsToFloat(a.UShort7));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mm256_cvtps_ph(v256 a, int rounding)
            {
                return new v128(
                    FloatToHalfBits(a.Float0, rounding),
                    FloatToHalfBits(a.Float1, rounding),
                    FloatToHalfBits(a.Float2, rounding),
                    FloatToHalfBits(a.Float3, rounding),
                    FloatToHalfBits(a.Float4, rounding),
                    FloatToHalfBits(a.Float5, rounding),
                    FloatToHalfBits(a.Float6, rounding),
                    FloatToHalfBits(a.Float7, rounding));
            }
        }
    }
}
