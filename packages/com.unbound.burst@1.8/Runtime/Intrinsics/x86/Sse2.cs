// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.CompilerServices;

namespace Unity.Burst.Intrinsics
{
    public static unsafe partial class X86
    {
        public static class Sse2
        {
            public static bool IsSse2Supported => false;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int SHUFFLE2(int x, int y) => ((x & 1) << 1) | (y & 1);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private static ulong Mask64(bool c) => c ? ulong.MaxValue : 0UL;

            // Integer addition
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 add_epi8(v128 a, v128 b)
            {
                v128 dst = default;
                byte* pa = &a.Byte0, pb = &b.Byte0, d = &dst.Byte0;
                for (int i = 0; i < 16; i++) d[i] = unchecked((byte)(pa[i] + pb[i]));
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 add_epi16(v128 a, v128 b)
            {
                v128 dst = default;
                short* pa = &a.SShort0, pb = &b.SShort0, d = &dst.SShort0;
                for (int i = 0; i < 8; i++) d[i] = unchecked((short)(pa[i] + pb[i]));
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            internal static ulong AddU32Pair(ulong x, ulong y)
            {
                uint lo = unchecked((uint)x + (uint)y);
                uint hi = unchecked((uint)(x >> 32) + (uint)(y >> 32));
                return ((ulong)hi << 32) | lo;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            internal static ulong SubU32Pair(ulong x, ulong y)
            {
                uint lo = unchecked((uint)x - (uint)y);
                uint hi = unchecked((uint)(x >> 32) - (uint)(y >> 32));
                return ((ulong)hi << 32) | lo;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 add_epi32(v128 a, v128 b)
            {
                a.SInt0 = unchecked(a.SInt0 + b.SInt0);
                a.SInt1 = unchecked(a.SInt1 + b.SInt1);
                a.SInt2 = unchecked(a.SInt2 + b.SInt2);
                a.SInt3 = unchecked(a.SInt3 + b.SInt3);
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 add_epi64(v128 a, v128 b)
            {
                a.SLong0 = unchecked(a.SLong0 + b.SLong0);
                a.SLong1 = unchecked(a.SLong1 + b.SLong1);
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 adds_epi8(v128 a, v128 b)
            {
                v128 dst = default;
                sbyte* pa = &a.SByte0, pb = &b.SByte0, d = &dst.SByte0;
                for (int i = 0; i < 16; i++) d[i] = ClampSByte(pa[i] + pb[i]);
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 adds_epi16(v128 a, v128 b)
            {
                v128 dst = default;
                short* pa = &a.SShort0, pb = &b.SShort0, d = &dst.SShort0;
                for (int i = 0; i < 8; i++) d[i] = ClampShort(pa[i] + pb[i]);
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 adds_epu8(v128 a, v128 b)
            {
                v128 dst = default;
                byte* pa = &a.Byte0, pb = &b.Byte0, d = &dst.Byte0;
                for (int i = 0; i < 16; i++) d[i] = ClampByte(pa[i] + pb[i]);
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 adds_epu16(v128 a, v128 b)
            {
                v128 dst = default;
                ushort* pa = &a.UShort0, pb = &b.UShort0, d = &dst.UShort0;
                for (int i = 0; i < 8; i++) d[i] = ClampUShort(pa[i] + pb[i]);
                return dst;
            }

            // Integer subtraction
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sub_epi8(v128 a, v128 b)
            {
                v128 dst = default;
                byte* pa = &a.Byte0, pb = &b.Byte0, d = &dst.Byte0;
                for (int i = 0; i < 16; i++) d[i] = unchecked((byte)(pa[i] - pb[i]));
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sub_epi16(v128 a, v128 b)
            {
                v128 dst = default;
                short* pa = &a.SShort0, pb = &b.SShort0, d = &dst.SShort0;
                for (int i = 0; i < 8; i++) d[i] = unchecked((short)(pa[i] - pb[i]));
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sub_epi32(v128 a, v128 b)
            {
                a.SInt0 = unchecked(a.SInt0 - b.SInt0);
                a.SInt1 = unchecked(a.SInt1 - b.SInt1);
                a.SInt2 = unchecked(a.SInt2 - b.SInt2);
                a.SInt3 = unchecked(a.SInt3 - b.SInt3);
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sub_epi64(v128 a, v128 b)
            {
                a.SLong0 = unchecked(a.SLong0 - b.SLong0);
                a.SLong1 = unchecked(a.SLong1 - b.SLong1);
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 subs_epi8(v128 a, v128 b)
            {
                v128 dst = default;
                sbyte* pa = &a.SByte0, pb = &b.SByte0, d = &dst.SByte0;
                for (int i = 0; i < 16; i++) d[i] = ClampSByte(pa[i] - pb[i]);
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 subs_epi16(v128 a, v128 b)
            {
                v128 dst = default;
                short* pa = &a.SShort0, pb = &b.SShort0, d = &dst.SShort0;
                for (int i = 0; i < 8; i++) d[i] = ClampShort(pa[i] - pb[i]);
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 subs_epu8(v128 a, v128 b)
            {
                v128 dst = default;
                byte* pa = &a.Byte0, pb = &b.Byte0, d = &dst.Byte0;
                for (int i = 0; i < 16; i++) d[i] = ClampByte(pa[i] - pb[i]);
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 subs_epu16(v128 a, v128 b)
            {
                v128 dst = default;
                ushort* pa = &a.UShort0, pb = &b.UShort0, d = &dst.UShort0;
                for (int i = 0; i < 8; i++) d[i] = ClampUShort(pa[i] - pb[i]);
                return dst;
            }

            // Double precision arithmetic
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 add_pd(v128 a, v128 b) => new v128(a.Double0 + b.Double0, a.Double1 + b.Double1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 add_sd(v128 a, v128 b) { a.Double0 += b.Double0; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sub_pd(v128 a, v128 b) => new v128(a.Double0 - b.Double0, a.Double1 - b.Double1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sub_sd(v128 a, v128 b) { a.Double0 -= b.Double0; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mul_pd(v128 a, v128 b) => new v128(a.Double0 * b.Double0, a.Double1 * b.Double1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mul_sd(v128 a, v128 b) { a.Double0 *= b.Double0; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 div_pd(v128 a, v128 b) => new v128(a.Double0 / b.Double0, a.Double1 / b.Double1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 div_sd(v128 a, v128 b) { a.Double0 /= b.Double0; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sqrt_pd(v128 a) => new v128(Math.Sqrt(a.Double0), Math.Sqrt(a.Double1));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sqrt_sd(v128 a, v128 b) { a.Double0 = Math.Sqrt(b.Double0); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 min_pd(v128 a, v128 b) => new v128(a.Double0 < b.Double0 ? a.Double0 : b.Double0, a.Double1 < b.Double1 ? a.Double1 : b.Double1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 min_sd(v128 a, v128 b) { a.Double0 = a.Double0 < b.Double0 ? a.Double0 : b.Double0; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 max_pd(v128 a, v128 b) => new v128(a.Double0 > b.Double0 ? a.Double0 : b.Double0, a.Double1 > b.Double1 ? a.Double1 : b.Double1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 max_sd(v128 a, v128 b) { a.Double0 = a.Double0 > b.Double0 ? a.Double0 : b.Double0; return a; }

            // Bitwise ops
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 and_pd(v128 a, v128 b) { a.ULong0 &= b.ULong0; a.ULong1 &= b.ULong1; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 and_si128(v128 a, v128 b) { a.ULong0 &= b.ULong0; a.ULong1 &= b.ULong1; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 andnot_pd(v128 a, v128 b) { a.ULong0 = ~a.ULong0 & b.ULong0; a.ULong1 = ~a.ULong1 & b.ULong1; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 andnot_si128(v128 a, v128 b) { a.ULong0 = ~a.ULong0 & b.ULong0; a.ULong1 = ~a.ULong1 & b.ULong1; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 or_pd(v128 a, v128 b) { a.ULong0 |= b.ULong0; a.ULong1 |= b.ULong1; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 or_si128(v128 a, v128 b) { a.ULong0 |= b.ULong0; a.ULong1 |= b.ULong1; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 xor_pd(v128 a, v128 b) { a.ULong0 ^= b.ULong0; a.ULong1 ^= b.ULong1; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 xor_si128(v128 a, v128 b)
            {
                a.ULong0 ^= b.ULong0;
                a.ULong1 ^= b.ULong1;
                return a;
            }

            // Averages & min/max/sad
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 avg_epu8(v128 a, v128 b)
            {
                v128 dst = default;
                byte* pa = &a.Byte0, pb = &b.Byte0, d = &dst.Byte0;
                for (int i = 0; i < 16; i++) d[i] = (byte)((pa[i] + pb[i] + 1) >> 1);
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 avg_epu16(v128 a, v128 b)
            {
                v128 dst = default;
                ushort* pa = &a.UShort0, pb = &b.UShort0, d = &dst.UShort0;
                for (int i = 0; i < 8; i++) d[i] = (ushort)((pa[i] + pb[i] + 1) >> 1);
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 min_epi16(v128 a, v128 b)
            {
                v128 dst = default;
                short* pa = &a.SShort0, pb = &b.SShort0, d = &dst.SShort0;
                for (int i = 0; i < 8; i++) d[i] = pa[i] < pb[i] ? pa[i] : pb[i];
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 max_epi16(v128 a, v128 b)
            {
                v128 dst = default;
                short* pa = &a.SShort0, pb = &b.SShort0, d = &dst.SShort0;
                for (int i = 0; i < 8; i++) d[i] = pa[i] > pb[i] ? pa[i] : pb[i];
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 min_epu8(v128 a, v128 b)
            {
                v128 dst = default;
                byte* pa = &a.Byte0, pb = &b.Byte0, d = &dst.Byte0;
                for (int i = 0; i < 16; i++) d[i] = pa[i] < pb[i] ? pa[i] : pb[i];
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 max_epu8(v128 a, v128 b)
            {
                v128 dst = default;
                byte* pa = &a.Byte0, pb = &b.Byte0, d = &dst.Byte0;
                for (int i = 0; i < 16; i++) d[i] = pa[i] > pb[i] ? pa[i] : pb[i];
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sad_epu8(v128 a, v128 b)
            {
                byte* pa = &a.Byte0, pb = &b.Byte0;
                ulong s0 = 0, s1 = 0;
                for (int i = 0; i < 8; i++)
                {
                    int d0 = pa[i] - pb[i];
                    s0 += (ulong)(d0 < 0 ? -d0 : d0);
                    int d1 = pa[i + 8] - pb[i + 8];
                    s1 += (ulong)(d1 < 0 ? -d1 : d1);
                }
                return new v128(s0, s1);
            }

            // Byte shifts
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 bslli_si128(v128 a, int imm8)
            {
                int shift = imm8 & 0xFF;
                v128 dst = default;
                if (shift >= 16) return dst;
                byte* pa = &a.Byte0, d = &dst.Byte0;
                for (int i = shift; i < 16; i++) d[i] = pa[i - shift];
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 bsrli_si128(v128 a, int imm8)
            {
                int shift = imm8 & 0xFF;
                v128 dst = default;
                if (shift >= 16) return dst;
                byte* pa = &a.Byte0, d = &dst.Byte0;
                for (int i = 0; i < 16 - shift; i++) d[i] = pa[i + shift];
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 slli_si128(v128 a, int imm8) => bslli_si128(a, imm8);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 srli_si128(v128 a, int imm8) => bsrli_si128(a, imm8);

            // Bit shifts
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 slli_epi16(v128 a, int imm8)
            {
                int s = imm8 & 0xFF;
                if (s >= 16) return default;
                v128 dst = default;
                ushort* pa = &a.UShort0, d = &dst.UShort0;
                for (int i = 0; i < 8; i++) d[i] = (ushort)(pa[i] << s);
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 slli_epi32(v128 a, int imm8)
            {
                int s = imm8 & 0xFF;
                if (s >= 32) return default;
                return new v128(a.UInt0 << s, a.UInt1 << s, a.UInt2 << s, a.UInt3 << s);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 slli_epi64(v128 a, int imm8)
            {
                int s = imm8 & 0xFF;
                if (s >= 64) return default;
                return new v128(a.ULong0 << s, a.ULong1 << s);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sll_epi16(v128 a, v128 count) => count.ULong0 >= 16UL ? default : slli_epi16(a, (int)count.ULong0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sll_epi32(v128 a, v128 count) => count.ULong0 >= 32UL ? default : slli_epi32(a, (int)count.ULong0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sll_epi64(v128 a, v128 count) => count.ULong0 >= 64UL ? default : slli_epi64(a, (int)count.ULong0);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 srli_epi16(v128 a, int imm8)
            {
                int s = imm8 & 0xFF;
                if (s >= 16) return default;
                v128 dst = default;
                ushort* pa = &a.UShort0, d = &dst.UShort0;
                for (int i = 0; i < 8; i++) d[i] = (ushort)(pa[i] >> s);
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 srli_epi32(v128 a, int imm8)
            {
                int s = imm8 & 0xFF;
                if (s >= 32) return default;
                return new v128(a.UInt0 >> s, a.UInt1 >> s, a.UInt2 >> s, a.UInt3 >> s);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 srli_epi64(v128 a, int imm8)
            {
                int s = imm8 & 0xFF;
                if (s >= 64) return default;
                return new v128(a.ULong0 >> s, a.ULong1 >> s);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 srl_epi16(v128 a, v128 count) => count.ULong0 >= 16UL ? default : srli_epi16(a, (int)count.ULong0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 srl_epi32(v128 a, v128 count) => count.ULong0 >= 32UL ? default : srli_epi32(a, (int)count.ULong0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 srl_epi64(v128 a, v128 count) => count.ULong0 >= 64UL ? default : srli_epi64(a, (int)count.ULong0);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 srai_epi16(v128 a, int imm8)
            {
                int s = imm8 & 0xFF;
                if (s > 15) s = 15;
                v128 dst = default;
                short* pa = &a.SShort0, d = &dst.SShort0;
                for (int i = 0; i < 8; i++) d[i] = (short)(pa[i] >> s);
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 srai_epi32(v128 a, int imm8)
            {
                int s = imm8 & 0xFF;
                if (s > 31) s = 31;
                return new v128(a.SInt0 >> s, a.SInt1 >> s, a.SInt2 >> s, a.SInt3 >> s);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sra_epi16(v128 a, v128 count) => srai_epi16(a, count.ULong0 > 15UL ? 15 : (int)count.ULong0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sra_epi32(v128 a, v128 count) => srai_epi32(a, count.ULong0 > 31UL ? 31 : (int)count.ULong0);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void clflush(void* ptr) { }

            // Integer comparisons
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpeq_epi8(v128 a, v128 b)
            {
                v128 dst = default;
                byte* pa = &a.Byte0, pb = &b.Byte0, d = &dst.Byte0;
                for (int i = 0; i < 16; i++) d[i] = pa[i] == pb[i] ? (byte)0xFF : (byte)0;
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpeq_epi16(v128 a, v128 b)
            {
                v128 dst = default;
                short* pa = &a.SShort0, pb = &b.SShort0, d = &dst.SShort0;
                for (int i = 0; i < 8; i++) d[i] = pa[i] == pb[i] ? (short)-1 : (short)0;
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpeq_epi32(v128 a, v128 b) => new v128(a.SInt0 == b.SInt0 ? -1 : 0, a.SInt1 == b.SInt1 ? -1 : 0, a.SInt2 == b.SInt2 ? -1 : 0, a.SInt3 == b.SInt3 ? -1 : 0);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpgt_epi8(v128 a, v128 b)
            {
                v128 dst = default;
                sbyte* pa = &a.SByte0, pb = &b.SByte0;
                byte* d = &dst.Byte0;
                for (int i = 0; i < 16; i++) d[i] = pa[i] > pb[i] ? (byte)0xFF : (byte)0;
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpgt_epi16(v128 a, v128 b)
            {
                v128 dst = default;
                short* pa = &a.SShort0, pb = &b.SShort0, d = &dst.SShort0;
                for (int i = 0; i < 8; i++) d[i] = pa[i] > pb[i] ? (short)-1 : (short)0;
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpgt_epi32(v128 a, v128 b) => new v128(a.SInt0 > b.SInt0 ? -1 : 0, a.SInt1 > b.SInt1 ? -1 : 0, a.SInt2 > b.SInt2 ? -1 : 0, a.SInt3 > b.SInt3 ? -1 : 0);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmplt_epi8(v128 a, v128 b) => cmpgt_epi8(b, a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmplt_epi16(v128 a, v128 b) => cmpgt_epi16(b, a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmplt_epi32(v128 a, v128 b) => cmpgt_epi32(b, a);

            // Double comparisons
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpeq_pd(v128 a, v128 b) => new v128(Mask64(a.Double0 == b.Double0), Mask64(a.Double1 == b.Double1));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpeq_sd(v128 a, v128 b) { a.ULong0 = Mask64(a.Double0 == b.Double0); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmplt_pd(v128 a, v128 b) => new v128(Mask64(a.Double0 < b.Double0), Mask64(a.Double1 < b.Double1));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmplt_sd(v128 a, v128 b) { a.ULong0 = Mask64(a.Double0 < b.Double0); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmple_pd(v128 a, v128 b) => new v128(Mask64(a.Double0 <= b.Double0), Mask64(a.Double1 <= b.Double1));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmple_sd(v128 a, v128 b) { a.ULong0 = Mask64(a.Double0 <= b.Double0); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpgt_pd(v128 a, v128 b) => new v128(Mask64(a.Double0 > b.Double0), Mask64(a.Double1 > b.Double1));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpgt_sd(v128 a, v128 b) { a.ULong0 = Mask64(a.Double0 > b.Double0); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpge_pd(v128 a, v128 b) => new v128(Mask64(a.Double0 >= b.Double0), Mask64(a.Double1 >= b.Double1));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpge_sd(v128 a, v128 b) { a.ULong0 = Mask64(a.Double0 >= b.Double0); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpneq_pd(v128 a, v128 b) => new v128(Mask64(a.Double0 != b.Double0), Mask64(a.Double1 != b.Double1));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpneq_sd(v128 a, v128 b) { a.ULong0 = Mask64(a.Double0 != b.Double0); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpnlt_pd(v128 a, v128 b) => new v128(Mask64(!(a.Double0 < b.Double0)), Mask64(!(a.Double1 < b.Double1)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpnlt_sd(v128 a, v128 b) { a.ULong0 = Mask64(!(a.Double0 < b.Double0)); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpnle_pd(v128 a, v128 b) => new v128(Mask64(!(a.Double0 <= b.Double0)), Mask64(!(a.Double1 <= b.Double1)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpnle_sd(v128 a, v128 b) { a.ULong0 = Mask64(!(a.Double0 <= b.Double0)); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpngt_pd(v128 a, v128 b) => new v128(Mask64(!(a.Double0 > b.Double0)), Mask64(!(a.Double1 > b.Double1)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpngt_sd(v128 a, v128 b) { a.ULong0 = Mask64(!(a.Double0 > b.Double0)); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpnge_pd(v128 a, v128 b) => new v128(Mask64(!(a.Double0 >= b.Double0)), Mask64(!(a.Double1 >= b.Double1)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpnge_sd(v128 a, v128 b) { a.ULong0 = Mask64(!(a.Double0 >= b.Double0)); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpord_pd(v128 a, v128 b) => new v128(Mask64(!double.IsNaN(a.Double0) && !double.IsNaN(b.Double0)), Mask64(!double.IsNaN(a.Double1) && !double.IsNaN(b.Double1)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpord_sd(v128 a, v128 b) { a.ULong0 = Mask64(!double.IsNaN(a.Double0) && !double.IsNaN(b.Double0)); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpunord_pd(v128 a, v128 b) => new v128(Mask64(double.IsNaN(a.Double0) || double.IsNaN(b.Double0)), Mask64(double.IsNaN(a.Double1) || double.IsNaN(b.Double1)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpunord_sd(v128 a, v128 b) { a.ULong0 = Mask64(double.IsNaN(a.Double0) || double.IsNaN(b.Double0)); return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int comieq_sd(v128 a, v128 b) => a.Double0 == b.Double0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int comilt_sd(v128 a, v128 b) => a.Double0 < b.Double0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int comile_sd(v128 a, v128 b) => a.Double0 <= b.Double0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int comigt_sd(v128 a, v128 b) => a.Double0 > b.Double0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int comige_sd(v128 a, v128 b) => a.Double0 >= b.Double0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int comineq_sd(v128 a, v128 b) => a.Double0 != b.Double0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int ucomieq_sd(v128 a, v128 b) => a.Double0 == b.Double0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int ucomilt_sd(v128 a, v128 b) => a.Double0 < b.Double0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int ucomile_sd(v128 a, v128 b) => a.Double0 <= b.Double0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int ucomigt_sd(v128 a, v128 b) => a.Double0 > b.Double0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int ucomige_sd(v128 a, v128 b) => a.Double0 >= b.Double0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int ucomineq_sd(v128 a, v128 b) => a.Double0 != b.Double0 ? 1 : 0;

            // Conversions
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtepi32_pd(v128 a) => new v128((double)a.SInt0, (double)a.SInt1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtepi32_ps(v128 a) => new v128((float)a.SInt0, (float)a.SInt1, (float)a.SInt2, (float)a.SInt3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtpd_epi32(v128 a) => new v128(RoundToInt32(a.Double0), RoundToInt32(a.Double1), 0, 0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtpd_ps(v128 a) => new v128((float)a.Double0, (float)a.Double1, 0f, 0f);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtps_epi32(v128 a) => new v128(RoundToInt32(a.Float0), RoundToInt32(a.Float1), RoundToInt32(a.Float2), RoundToInt32(a.Float3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtps_pd(v128 a) => new v128((double)a.Float0, (double)a.Float1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static double cvtsd_f64(v128 a) => a.Double0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int cvtsd_si32(v128 a) => RoundToInt32(a.Double0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static long cvtsd_si64(v128 a) => RoundToInt64(a.Double0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static long cvtsd_si64x(v128 a) => RoundToInt64(a.Double0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtsd_ss(v128 a, v128 b) { a.Float0 = (float)b.Double0; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int cvtsi128_si32(v128 a) => a.SInt0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static long cvtsi128_si64(v128 a) => a.SLong0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static long cvtsi128_si64x(v128 a) => a.SLong0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtsi32_sd(v128 a, int b) { a.Double0 = b; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtsi32_si128(int a) => new v128(a, 0, 0, 0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtsi64_sd(v128 a, long b) { a.Double0 = b; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtsi64_si128(long a) => new v128(a, 0L);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtsi64x_sd(v128 a, long b) { a.Double0 = b; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtsi64x_si128(long a) => new v128(a, 0L);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtss_sd(v128 a, v128 b) { a.Double0 = b.Float0; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvttpd_epi32(v128 a) => new v128(TruncToInt32(a.Double0), TruncToInt32(a.Double1), 0, 0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvttps_epi32(v128 a) => new v128(TruncToInt32(a.Float0), TruncToInt32(a.Float1), TruncToInt32(a.Float2), TruncToInt32(a.Float3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int cvttsd_si32(v128 a) => TruncToInt32(a.Double0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static long cvttsd_si64(v128 a) => TruncToInt64(a.Double0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static long cvttsd_si64x(v128 a) => TruncToInt64(a.Double0);

            // Extract / Insert / Load / Store
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static ushort extract_epi16(v128 a, int imm8) => (&a.UShort0)[imm8 & 7];
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 insert_epi16(v128 a, int i, int imm8) { (&a.UShort0)[imm8 & 7] = (ushort)i; return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 load_si128(void* ptr) => *(v128*)(ptr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 loadu_si128(void* ptr) => *(v128*)(ptr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 loadu_si32(void* mem_addr)
            {
                v128 dst = default;
                dst.UInt0 = *(uint*)(mem_addr);
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void store_si128(void* ptr, v128 val) => *(v128*)ptr = val;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void storeu_si128(void* ptr, v128 val) => *(v128*)ptr = val;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void storeu_si32(void* mem_addr, v128 a) => *(uint*)mem_addr = a.UInt0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void stream_pd(void* mem_addr, v128 a) => *(v128*)mem_addr = a;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void stream_si128(void* mem_addr, v128 a) => *(v128*)mem_addr = a;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void stream_si32(int* mem_addr, int a) => *mem_addr = a;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void stream_si64(long* mem_addr, long a) => *mem_addr = a;

            // Multiply & madd
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 madd_epi16(v128 a, v128 b)
            {
                return new v128(
                    a.SShort0 * b.SShort0 + a.SShort1 * b.SShort1,
                    a.SShort2 * b.SShort2 + a.SShort3 * b.SShort3,
                    a.SShort4 * b.SShort4 + a.SShort5 * b.SShort5,
                    a.SShort6 * b.SShort6 + a.SShort7 * b.SShort7);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mul_epu32(v128 a, v128 b) => new v128((ulong)a.UInt0 * b.UInt0, (ulong)a.UInt2 * b.UInt2);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mulhi_epi16(v128 a, v128 b)
            {
                v128 dst = default;
                short* pa = &a.SShort0, pb = &b.SShort0, d = &dst.SShort0;
                for (int i = 0; i < 8; i++) d[i] = (short)((pa[i] * pb[i]) >> 16);
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mulhi_epu16(v128 a, v128 b)
            {
                v128 dst = default;
                ushort* pa = &a.UShort0, pb = &b.UShort0, d = &dst.UShort0;
                for (int i = 0; i < 8; i++) d[i] = (ushort)(((uint)pa[i] * pb[i]) >> 16);
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mullo_epi16(v128 a, v128 b)
            {
                v128 dst = default;
                short* pa = &a.SShort0, pb = &b.SShort0, d = &dst.SShort0;
                for (int i = 0; i < 8; i++) d[i] = unchecked((short)(pa[i] * pb[i]));
                return dst;
            }

            // Moves & movemask
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 move_epi64(v128 a) => new v128(a.ULong0, 0UL);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 move_sd(v128 a, v128 b) { a.Double0 = b.Double0; return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int movemask_epi8(v128 a)
            {
                byte* p = &a.Byte0;
                int mask = 0;
                for (int i = 0; i < 16; i++)
                {
                    mask |= ((p[i] >> 7) & 1) << i;
                }
                return mask;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int movemask_pd(v128 a)
            {
                return (int)(((a.ULong0 >> 63) & 1UL) | (((a.ULong1 >> 63) & 1UL) << 1));
            }

            // Pack
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 packs_epi16(v128 a, v128 b)
            {
                return new v128(
                    ClampSByte(a.SShort0), ClampSByte(a.SShort1), ClampSByte(a.SShort2), ClampSByte(a.SShort3),
                    ClampSByte(a.SShort4), ClampSByte(a.SShort5), ClampSByte(a.SShort6), ClampSByte(a.SShort7),
                    ClampSByte(b.SShort0), ClampSByte(b.SShort1), ClampSByte(b.SShort2), ClampSByte(b.SShort3),
                    ClampSByte(b.SShort4), ClampSByte(b.SShort5), ClampSByte(b.SShort6), ClampSByte(b.SShort7));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 packs_epi32(v128 a, v128 b)
            {
                return new v128(
                    ClampShort(a.SInt0), ClampShort(a.SInt1), ClampShort(a.SInt2), ClampShort(a.SInt3),
                    ClampShort(b.SInt0), ClampShort(b.SInt1), ClampShort(b.SInt2), ClampShort(b.SInt3));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 packus_epi16(v128 a, v128 b)
            {
                return new v128(
                    ClampByte(a.SShort0), ClampByte(a.SShort1), ClampByte(a.SShort2), ClampByte(a.SShort3),
                    ClampByte(a.SShort4), ClampByte(a.SShort5), ClampByte(a.SShort6), ClampByte(a.SShort7),
                    ClampByte(b.SShort0), ClampByte(b.SShort1), ClampByte(b.SShort2), ClampByte(b.SShort3),
                    ClampByte(b.SShort4), ClampByte(b.SShort5), ClampByte(b.SShort6), ClampByte(b.SShort7));
            }

            // Setters
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 set1_epi8(sbyte a) => new v128(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 set1_epi16(short a) => new v128(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 set1_epi32(int a) => new v128(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 set1_epi64x(long a) => new v128(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 set1_pd(double a) => new v128(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 set_pd1(double a) => new v128(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 set_sd(double a) => new v128(a, 0.0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 setzero_si128() => default;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 set_epi8(sbyte e15_, sbyte e14_, sbyte e13_, sbyte e12_, sbyte e11_, sbyte e10_, sbyte e9_, sbyte e8_, sbyte e7_, sbyte e6_, sbyte e5_, sbyte e4_, sbyte e3_, sbyte e2_, sbyte e1_, sbyte e0_)
                => new v128(e0_, e1_, e2_, e3_, e4_, e5_, e6_, e7_, e8_, e9_, e10_, e11_, e12_, e13_, e14_, e15_);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 setr_epi8(sbyte e15_, sbyte e14_, sbyte e13_, sbyte e12_, sbyte e11_, sbyte e10_, sbyte e9_, sbyte e8_, sbyte e7_, sbyte e6_, sbyte e5_, sbyte e4_, sbyte e3_, sbyte e2_, sbyte e1_, sbyte e0_)
                => new v128(e15_, e14_, e13_, e12_, e11_, e10_, e9_, e8_, e7_, e6_, e5_, e4_, e3_, e2_, e1_, e0_);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 set_epi16(short e7, short e6, short e5, short e4, short e3, short e2, short e1, short e0)
                => new v128(e0, e1, e2, e3, e4, e5, e6, e7);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 setr_epi16(short e7, short e6, short e5, short e4, short e3, short e2, short e1, short e0)
                => new v128(e7, e6, e5, e4, e3, e2, e1, e0);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 set_epi32(int e3, int e2, int e1, int e0) => new v128(e0, e1, e2, e3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 setr_epi32(int e3, int e2, int e1, int e0) => new v128(e3, e2, e1, e0);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 set_epi64x(long e1, long e0) => new v128(e0, e1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 set_pd(double e1, double e0) => new v128(e0, e1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 setr_pd(double e1, double e0) => new v128(e1, e0);

            // Shuffles & unpacks
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 shuffle_epi32(v128 a, int imm8)
            {
                int* pa = &a.SInt0;
                return new v128(pa[imm8 & 3], pa[(imm8 >> 2) & 3], pa[(imm8 >> 4) & 3], pa[(imm8 >> 6) & 3]);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 shuffle_pd(v128 a, v128 b, int imm8)
            {
                return new v128((imm8 & 1) != 0 ? a.Double1 : a.Double0, (imm8 & 2) != 0 ? b.Double1 : b.Double0);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 shufflelo_epi16(v128 a, int imm8)
            {
                short* pa = &a.SShort0;
                return new v128(pa[imm8 & 3], pa[(imm8 >> 2) & 3], pa[(imm8 >> 4) & 3], pa[(imm8 >> 6) & 3], a.SShort4, a.SShort5, a.SShort6, a.SShort7);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 shufflehi_epi16(v128 a, int imm8)
            {
                short* pa = &a.SShort0;
                return new v128(a.SShort0, a.SShort1, a.SShort2, a.SShort3, pa[4 + (imm8 & 3)], pa[4 + ((imm8 >> 2) & 3)], pa[4 + ((imm8 >> 4) & 3)], pa[4 + ((imm8 >> 6) & 3)]);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 unpacklo_epi8(v128 a, v128 b)
                => new v128(a.Byte0, b.Byte0, a.Byte1, b.Byte1, a.Byte2, b.Byte2, a.Byte3, b.Byte3, a.Byte4, b.Byte4, a.Byte5, b.Byte5, a.Byte6, b.Byte6, a.Byte7, b.Byte7);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 unpackhi_epi8(v128 a, v128 b)
                => new v128(a.Byte8, b.Byte8, a.Byte9, b.Byte9, a.Byte10, b.Byte10, a.Byte11, b.Byte11, a.Byte12, b.Byte12, a.Byte13, b.Byte13, a.Byte14, b.Byte14, a.Byte15, b.Byte15);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 unpacklo_epi16(v128 a, v128 b)
                => new v128(a.SShort0, b.SShort0, a.SShort1, b.SShort1, a.SShort2, b.SShort2, a.SShort3, b.SShort3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 unpackhi_epi16(v128 a, v128 b)
                => new v128(a.SShort4, b.SShort4, a.SShort5, b.SShort5, a.SShort6, b.SShort6, a.SShort7, b.SShort7);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 unpacklo_epi32(v128 a, v128 b) => new v128(a.SInt0, b.SInt0, a.SInt1, b.SInt1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 unpackhi_epi32(v128 a, v128 b) => new v128(a.SInt2, b.SInt2, a.SInt3, b.SInt3);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 unpacklo_epi64(v128 a, v128 b) => new v128(a.SLong0, b.SLong0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 unpackhi_epi64(v128 a, v128 b) => new v128(a.SLong1, b.SLong1);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 unpacklo_pd(v128 a, v128 b) => new v128(a.Double0, b.Double0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 unpackhi_pd(v128 a, v128 b) => new v128(a.Double1, b.Double1);
        }
    }
}
