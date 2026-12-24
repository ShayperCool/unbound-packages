// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.CompilerServices;

namespace Unity.Burst.Intrinsics
{
    public static unsafe partial class X86
    {
        public static class Sse4_1
        {
            public static bool IsSse41Supported => false;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int MK_INSERTPS_NDX(int srcField, int dstField, int zeroMask)
            {
                return ((srcField & 3) << 6) | ((dstField & 3) << 4) | (zeroMask & 0xF);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 blend_epi16(v128 a, v128 b, int imm8)
            {
                v128 dst = default;
                short* pa = &a.SShort0;
                short* pb = &b.SShort0;
                short* d = &dst.SShort0;
                for (int i = 0; i < 8; i++) d[i] = ((imm8 >> i) & 1) != 0 ? pb[i] : pa[i];
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 blend_pd(v128 a, v128 b, int imm8)
            {
                return new v128((imm8 & 1) != 0 ? b.Double0 : a.Double0, (imm8 & 2) != 0 ? b.Double1 : a.Double1);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 blend_ps(v128 a, v128 b, int imm8)
            {
                return new v128(
                    (imm8 & 1) != 0 ? b.Float0 : a.Float0,
                    (imm8 & 2) != 0 ? b.Float1 : a.Float1,
                    (imm8 & 4) != 0 ? b.Float2 : a.Float2,
                    (imm8 & 8) != 0 ? b.Float3 : a.Float3);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 blendv_epi8(v128 a, v128 b, v128 mask)
            {
                v128 dst = default;
                byte* pa = &a.Byte0;
                byte* pb = &b.Byte0;
                byte* pm = &mask.Byte0;
                byte* d = &dst.Byte0;
                for (int i = 0; i < 16; i++) d[i] = (pm[i] & 0x80) != 0 ? pb[i] : pa[i];
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 blendv_pd(v128 a, v128 b, v128 mask)
            {
                return new v128(
                    (mask.ULong0 & 0x8000000000000000UL) != 0 ? b.Double0 : a.Double0,
                    (mask.ULong1 & 0x8000000000000000UL) != 0 ? b.Double1 : a.Double1);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 blendv_ps(v128 a, v128 b, v128 mask)
            {
                return new v128(
                    (mask.UInt0 & 0x80000000u) != 0 ? b.Float0 : a.Float0,
                    (mask.UInt1 & 0x80000000u) != 0 ? b.Float1 : a.Float1,
                    (mask.UInt2 & 0x80000000u) != 0 ? b.Float2 : a.Float2,
                    (mask.UInt3 & 0x80000000u) != 0 ? b.Float3 : a.Float3);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 ceil_pd(v128 a) => new v128(Math.Ceiling(a.Double0), Math.Ceiling(a.Double1));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 ceil_ps(v128 a) => new v128(MathF.Ceiling(a.Float0), MathF.Ceiling(a.Float1), MathF.Ceiling(a.Float2), MathF.Ceiling(a.Float3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 ceil_sd(v128 a, v128 b) { a.Double0 = Math.Ceiling(b.Double0); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 ceil_ss(v128 a, v128 b) { a.Float0 = MathF.Ceiling(b.Float0); return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 floor_pd(v128 a) => new v128(Math.Floor(a.Double0), Math.Floor(a.Double1));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 floor_ps(v128 a) => new v128(MathF.Floor(a.Float0), MathF.Floor(a.Float1), MathF.Floor(a.Float2), MathF.Floor(a.Float3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 floor_sd(v128 a, v128 b) { a.Double0 = Math.Floor(b.Double0); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 floor_ss(v128 a, v128 b) { a.Float0 = MathF.Floor(b.Float0); return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 round_pd(v128 a, int rounding) => new v128(RoundDouble(a.Double0, rounding), RoundDouble(a.Double1, rounding));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 round_ps(v128 a, int rounding) => new v128(RoundFloat(a.Float0, rounding), RoundFloat(a.Float1, rounding), RoundFloat(a.Float2, rounding), RoundFloat(a.Float3, rounding));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 round_sd(v128 a, v128 b, int rounding) { a.Double0 = RoundDouble(b.Double0, rounding); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 round_ss(v128 a, v128 b, int rounding) { a.Float0 = RoundFloat(b.Float0, rounding); return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpeq_epi64(v128 a, v128 b) => new v128(a.SLong0 == b.SLong0 ? -1L : 0L, a.SLong1 == b.SLong1 ? -1L : 0L);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtepi8_epi16(v128 a) => new v128((short)a.SByte0, (short)a.SByte1, (short)a.SByte2, (short)a.SByte3, (short)a.SByte4, (short)a.SByte5, (short)a.SByte6, (short)a.SByte7);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtepi8_epi32(v128 a) => new v128((int)a.SByte0, (int)a.SByte1, (int)a.SByte2, (int)a.SByte3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtepi8_epi64(v128 a) => new v128((long)a.SByte0, (long)a.SByte1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtepi16_epi32(v128 a) => new v128((int)a.SShort0, (int)a.SShort1, (int)a.SShort2, (int)a.SShort3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtepi16_epi64(v128 a) => new v128((long)a.SShort0, (long)a.SShort1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtepi32_epi64(v128 a) => new v128((long)a.SInt0, (long)a.SInt1);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtepu8_epi16(v128 a) => new v128((short)a.Byte0, (short)a.Byte1, (short)a.Byte2, (short)a.Byte3, (short)a.Byte4, (short)a.Byte5, (short)a.Byte6, (short)a.Byte7);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtepu8_epi32(v128 a) => new v128((int)a.Byte0, (int)a.Byte1, (int)a.Byte2, (int)a.Byte3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtepu8_epi64(v128 a) => new v128((long)a.Byte0, (long)a.Byte1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtepu16_epi32(v128 a) => new v128((int)a.UShort0, (int)a.UShort1, (int)a.UShort2, (int)a.UShort3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtepu16_epi64(v128 a) => new v128((long)a.UShort0, (long)a.UShort1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtepu32_epi64(v128 a) => new v128((long)a.UInt0, (long)a.UInt1);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 dp_pd(v128 a, v128 b, int imm8)
            {
                double sum = ((imm8 & 0x10) != 0 ? a.Double0 * b.Double0 : 0.0)
                           + ((imm8 & 0x20) != 0 ? a.Double1 * b.Double1 : 0.0);
                return new v128((imm8 & 1) != 0 ? sum : 0.0, (imm8 & 2) != 0 ? sum : 0.0);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 dp_ps(v128 a, v128 b, int imm8)
            {
                float sum = ((imm8 & 0x10) != 0 ? a.Float0 * b.Float0 : 0.0f)
                          + ((imm8 & 0x20) != 0 ? a.Float1 * b.Float1 : 0.0f)
                          + ((imm8 & 0x40) != 0 ? a.Float2 * b.Float2 : 0.0f)
                          + ((imm8 & 0x80) != 0 ? a.Float3 * b.Float3 : 0.0f);
                return new v128(
                    (imm8 & 1) != 0 ? sum : 0.0f,
                    (imm8 & 2) != 0 ? sum : 0.0f,
                    (imm8 & 4) != 0 ? sum : 0.0f,
                    (imm8 & 8) != 0 ? sum : 0.0f);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static byte extract_epi8(v128 a, int imm8) => (&a.Byte0)[imm8 & 15];
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int extract_epi32(v128 a, int imm8) => (&a.SInt0)[imm8 & 3];
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static long extract_epi64(v128 a, int imm8) => (&a.SLong0)[imm8 & 1];
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int extract_ps(v128 a, int imm8) => (&a.SInt0)[imm8 & 3];
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static float extractf_ps(v128 a, int imm8) => (&a.Float0)[imm8 & 3];

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 insert_epi8(v128 a, byte i, int imm8) { (&a.Byte0)[imm8 & 15] = i; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 insert_epi32(v128 a, int i, int imm8) { (&a.SInt0)[imm8 & 3] = i; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 insert_epi64(v128 a, long i, int imm8) { (&a.SLong0)[imm8 & 1] = i; return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 insert_ps(v128 a, v128 b, int imm8)
            {
                float val = (&b.Float0)[(imm8 >> 6) & 3];
                (&a.Float0)[(imm8 >> 4) & 3] = val;
                if ((imm8 & 1) != 0) a.Float0 = 0f;
                if ((imm8 & 2) != 0) a.Float1 = 0f;
                if ((imm8 & 4) != 0) a.Float2 = 0f;
                if ((imm8 & 8) != 0) a.Float3 = 0f;
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 max_epi8(v128 a, v128 b)
            {
                v128 dst = default;
                sbyte* pa = &a.SByte0, pb = &b.SByte0, d = &dst.SByte0;
                for (int i = 0; i < 16; i++) d[i] = pa[i] > pb[i] ? pa[i] : pb[i];
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 max_epi32(v128 a, v128 b) => new v128(Math.Max(a.SInt0, b.SInt0), Math.Max(a.SInt1, b.SInt1), Math.Max(a.SInt2, b.SInt2), Math.Max(a.SInt3, b.SInt3));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 max_epu16(v128 a, v128 b)
            {
                v128 dst = default;
                ushort* pa = &a.UShort0, pb = &b.UShort0, d = &dst.UShort0;
                for (int i = 0; i < 8; i++) d[i] = pa[i] > pb[i] ? pa[i] : pb[i];
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 max_epu32(v128 a, v128 b) => new v128(Math.Max(a.UInt0, b.UInt0), Math.Max(a.UInt1, b.UInt1), Math.Max(a.UInt2, b.UInt2), Math.Max(a.UInt3, b.UInt3));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 min_epi8(v128 a, v128 b)
            {
                v128 dst = default;
                sbyte* pa = &a.SByte0, pb = &b.SByte0, d = &dst.SByte0;
                for (int i = 0; i < 16; i++) d[i] = pa[i] < pb[i] ? pa[i] : pb[i];
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 min_epi32(v128 a, v128 b) => new v128(Math.Min(a.SInt0, b.SInt0), Math.Min(a.SInt1, b.SInt1), Math.Min(a.SInt2, b.SInt2), Math.Min(a.SInt3, b.SInt3));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 min_epu16(v128 a, v128 b)
            {
                v128 dst = default;
                ushort* pa = &a.UShort0, pb = &b.UShort0, d = &dst.UShort0;
                for (int i = 0; i < 8; i++) d[i] = pa[i] < pb[i] ? pa[i] : pb[i];
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 min_epu32(v128 a, v128 b) => new v128(Math.Min(a.UInt0, b.UInt0), Math.Min(a.UInt1, b.UInt1), Math.Min(a.UInt2, b.UInt2), Math.Min(a.UInt3, b.UInt3));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 minpos_epu16(v128 a)
            {
                ushort* pa = &a.UShort0;
                ushort minVal = pa[0];
                ushort minIdx = 0;
                for (ushort i = 1; i < 8; i++)
                {
                    if (pa[i] < minVal)
                    {
                        minVal = pa[i];
                        minIdx = i;
                    }
                }
                return new v128(minVal, minIdx, 0, 0, 0, 0, 0, 0);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mpsadbw_epu8(v128 a, v128 b, int imm8)
            {
                int aOffset = ((imm8 >> 2) & 1) * 4;
                int bOffset = (imm8 & 3) * 4;
                v128 dst = default;
                byte* pa = &a.Byte0;
                byte* pb = &b.Byte0;
                ushort* d = &dst.UShort0;
                for (int j = 0; j < 8; j++)
                {
                    int sum = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        int diff = pa[aOffset + j + k] - pb[bOffset + k];
                        sum += diff < 0 ? -diff : diff;
                    }
                    d[j] = (ushort)sum;
                }
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mul_epi32(v128 a, v128 b) => new v128((long)a.SInt0 * b.SInt0, (long)a.SInt2 * b.SInt2);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mullo_epi32(v128 a, v128 b) => new v128(unchecked(a.SInt0 * b.SInt0), unchecked(a.SInt1 * b.SInt1), unchecked(a.SInt2 * b.SInt2), unchecked(a.SInt3 * b.SInt3));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 packus_epi32(v128 a, v128 b)
            {
                return new v128(
                    ClampUShort(a.SInt0), ClampUShort(a.SInt1), ClampUShort(a.SInt2), ClampUShort(a.SInt3),
                    ClampUShort(b.SInt0), ClampUShort(b.SInt1), ClampUShort(b.SInt2), ClampUShort(b.SInt3));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 stream_load_si128(void* mem_addr) => *(v128*)mem_addr;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int testz_si128(v128 a, v128 b) => ((a.ULong0 & b.ULong0) == 0UL && (a.ULong1 & b.ULong1) == 0UL) ? 1 : 0;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int testc_si128(v128 a, v128 b) => ((~a.ULong0 & b.ULong0) == 0UL && (~a.ULong1 & b.ULong1) == 0UL) ? 1 : 0;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int testnzc_si128(v128 a, v128 b) => (testz_si128(a, b) == 0 && testc_si128(a, b) == 0) ? 1 : 0;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int test_all_ones(v128 a) => (a.ULong0 == ulong.MaxValue && a.ULong1 == ulong.MaxValue) ? 1 : 0;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int test_all_zeros(v128 a, v128 mask) => testz_si128(a, mask);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int test_mix_ones_zeroes(v128 a, v128 mask) => testnzc_si128(a, mask);
        }
    }
}
