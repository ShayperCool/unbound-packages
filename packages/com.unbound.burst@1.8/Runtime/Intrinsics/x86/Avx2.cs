// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.CompilerServices;

namespace Unity.Burst.Intrinsics
{
    public static unsafe partial class X86
    {
        public static class Avx2
        {
            public static bool IsAvx2Supported => false;

            // 128-bit AVX2 ops
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 blend_epi32(v128 a, v128 b, int imm8) => new v128(
                (imm8 & 1) != 0 ? b.SInt0 : a.SInt0,
                (imm8 & 2) != 0 ? b.SInt1 : a.SInt1,
                (imm8 & 4) != 0 ? b.SInt2 : a.SInt2,
                (imm8 & 8) != 0 ? b.SInt3 : a.SInt3);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 broadcastb_epi8(v128 a) => new v128(a.Byte0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 broadcastw_epi16(v128 a) => new v128(a.UShort0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 broadcastd_epi32(v128 a) => new v128(a.UInt0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 broadcastq_epi64(v128 a) => new v128(a.ULong0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 broadcastss_ps(v128 a) => new v128(a.Float0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 broadcastsd_pd(v128 a) => new v128(a.Double0);

            // 128-bit gathers
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 i32gather_epi32(void* base_addr, v128 vindex, int scale)
            {
                byte* b = (byte*)base_addr;
                return new v128(
                    *(int*)(b + (long)vindex.SInt0 * scale),
                    *(int*)(b + (long)vindex.SInt1 * scale),
                    *(int*)(b + (long)vindex.SInt2 * scale),
                    *(int*)(b + (long)vindex.SInt3 * scale));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 i32gather_ps(void* base_addr, v128 vindex, int scale) => i32gather_epi32(base_addr, vindex, scale);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 i32gather_epi64(void* base_addr, v128 vindex, int scale)
            {
                byte* b = (byte*)base_addr;
                return new v128(
                    *(long*)(b + (long)vindex.SInt0 * scale),
                    *(long*)(b + (long)vindex.SInt1 * scale));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 i32gather_pd(void* base_addr, v128 vindex, int scale) => i32gather_epi64(base_addr, vindex, scale);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 i64gather_epi32(void* base_addr, v128 vindex, int scale)
            {
                byte* b = (byte*)base_addr;
                return new v128(
                    *(int*)(b + vindex.SLong0 * scale),
                    *(int*)(b + vindex.SLong1 * scale),
                    0, 0);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 i64gather_ps(void* base_addr, v128 vindex, int scale) => i64gather_epi32(base_addr, vindex, scale);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 i64gather_epi64(void* base_addr, v128 vindex, int scale)
            {
                byte* b = (byte*)base_addr;
                return new v128(
                    *(long*)(b + vindex.SLong0 * scale),
                    *(long*)(b + vindex.SLong1 * scale));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 i64gather_pd(void* base_addr, v128 vindex, int scale) => i64gather_epi64(base_addr, vindex, scale);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mask_i32gather_epi32(v128 src, void* base_addr, v128 vindex, v128 mask, int scale)
            {
                byte* b = (byte*)base_addr;
                return new v128(
                    mask.SInt0 < 0 ? *(int*)(b + (long)vindex.SInt0 * scale) : src.SInt0,
                    mask.SInt1 < 0 ? *(int*)(b + (long)vindex.SInt1 * scale) : src.SInt1,
                    mask.SInt2 < 0 ? *(int*)(b + (long)vindex.SInt2 * scale) : src.SInt2,
                    mask.SInt3 < 0 ? *(int*)(b + (long)vindex.SInt3 * scale) : src.SInt3);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mask_i32gather_ps(v128 src, void* base_addr, v128 vindex, v128 mask, int scale) => mask_i32gather_epi32(src, base_addr, vindex, mask, scale);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mask_i32gather_epi64(v128 src, void* base_addr, v128 vindex, v128 mask, int scale)
            {
                byte* b = (byte*)base_addr;
                return new v128(
                    mask.SLong0 < 0 ? *(long*)(b + (long)vindex.SInt0 * scale) : src.SLong0,
                    mask.SLong1 < 0 ? *(long*)(b + (long)vindex.SInt1 * scale) : src.SLong1);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mask_i32gather_pd(v128 src, void* base_addr, v128 vindex, v128 mask, int scale) => mask_i32gather_epi64(src, base_addr, vindex, mask, scale);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mask_i64gather_epi32(v128 src, void* base_addr, v128 vindex, v128 mask, int scale)
            {
                byte* b = (byte*)base_addr;
                return new v128(
                    mask.SInt0 < 0 ? *(int*)(b + vindex.SLong0 * scale) : src.SInt0,
                    mask.SInt1 < 0 ? *(int*)(b + vindex.SLong1 * scale) : src.SInt1,
                    0, 0);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mask_i64gather_ps(v128 src, void* base_addr, v128 vindex, v128 mask, int scale) => mask_i64gather_epi32(src, base_addr, vindex, mask, scale);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mask_i64gather_epi64(v128 src, void* base_addr, v128 vindex, v128 mask, int scale)
            {
                byte* b = (byte*)base_addr;
                return new v128(
                    mask.SLong0 < 0 ? *(long*)(b + vindex.SLong0 * scale) : src.SLong0,
                    mask.SLong1 < 0 ? *(long*)(b + vindex.SLong1 * scale) : src.SLong1);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mask_i64gather_pd(v128 src, void* base_addr, v128 vindex, v128 mask, int scale) => mask_i64gather_epi64(src, base_addr, vindex, mask, scale);

            // 128-bit maskload/maskstore & variable shifts
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 maskload_epi32(void* mem_addr, v128 mask)
            {
                int* p = (int*)mem_addr;
                return new v128(
                    mask.SInt0 < 0 ? p[0] : 0,
                    mask.SInt1 < 0 ? p[1] : 0,
                    mask.SInt2 < 0 ? p[2] : 0,
                    mask.SInt3 < 0 ? p[3] : 0);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 maskload_epi64(void* mem_addr, v128 mask)
            {
                long* p = (long*)mem_addr;
                return new v128(mask.SLong0 < 0 ? p[0] : 0L, mask.SLong1 < 0 ? p[1] : 0L);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void maskstore_epi32(void* mem_addr, v128 mask, v128 a)
            {
                int* p = (int*)mem_addr;
                if (mask.SInt0 < 0) p[0] = a.SInt0;
                if (mask.SInt1 < 0) p[1] = a.SInt1;
                if (mask.SInt2 < 0) p[2] = a.SInt2;
                if (mask.SInt3 < 0) p[3] = a.SInt3;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void maskstore_epi64(void* mem_addr, v128 mask, v128 a)
            {
                long* p = (long*)mem_addr;
                if (mask.SLong0 < 0) p[0] = a.SLong0;
                if (mask.SLong1 < 0) p[1] = a.SLong1;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sllv_epi32(v128 a, v128 count) => new v128(
                count.UInt0 >= 32u ? 0u : a.UInt0 << (int)count.UInt0,
                count.UInt1 >= 32u ? 0u : a.UInt1 << (int)count.UInt1,
                count.UInt2 >= 32u ? 0u : a.UInt2 << (int)count.UInt2,
                count.UInt3 >= 32u ? 0u : a.UInt3 << (int)count.UInt3);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sllv_epi64(v128 a, v128 count) => new v128(
                count.ULong0 >= 64UL ? 0UL : a.ULong0 << (int)count.ULong0,
                count.ULong1 >= 64UL ? 0UL : a.ULong1 << (int)count.ULong1);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 srlv_epi32(v128 a, v128 count) => new v128(
                count.UInt0 >= 32u ? 0u : a.UInt0 >> (int)count.UInt0,
                count.UInt1 >= 32u ? 0u : a.UInt1 >> (int)count.UInt1,
                count.UInt2 >= 32u ? 0u : a.UInt2 >> (int)count.UInt2,
                count.UInt3 >= 32u ? 0u : a.UInt3 >> (int)count.UInt3);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 srlv_epi64(v128 a, v128 count) => new v128(
                count.ULong0 >= 64UL ? 0UL : a.ULong0 >> (int)count.ULong0,
                count.ULong1 >= 64UL ? 0UL : a.ULong1 >> (int)count.ULong1);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 srav_epi32(v128 a, v128 count) => new v128(
                a.SInt0 >> (int)Math.Min(count.UInt0, 31u),
                a.SInt1 >> (int)Math.Min(count.UInt1, 31u),
                a.SInt2 >> (int)Math.Min(count.UInt2, 31u),
                a.SInt3 >> (int)Math.Min(count.UInt3, 31u));

            // 256-bit arithmetic (hardware-accelerated hot paths)
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_add_epi8(v256 a, v256 b)
            {
                return new v256(Sse2.add_epi8(a.Lo128, b.Lo128), Sse2.add_epi8(a.Hi128, b.Hi128));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_add_epi16(v256 a, v256 b)
            {
                return new v256(Sse2.add_epi16(a.Lo128, b.Lo128), Sse2.add_epi16(a.Hi128, b.Hi128));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_add_epi32(v256 a, v256 b)
            {
                a.ULong0 = Sse2.AddU32Pair(a.ULong0, b.ULong0);
                a.ULong1 = Sse2.AddU32Pair(a.ULong1, b.ULong1);
                a.ULong2 = Sse2.AddU32Pair(a.ULong2, b.ULong2);
                a.ULong3 = Sse2.AddU32Pair(a.ULong3, b.ULong3);
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_add_epi64(v256 a, v256 b)
            {
                a.ULong0 = unchecked(a.ULong0 + b.ULong0);
                a.ULong1 = unchecked(a.ULong1 + b.ULong1);
                a.ULong2 = unchecked(a.ULong2 + b.ULong2);
                a.ULong3 = unchecked(a.ULong3 + b.ULong3);
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sub_epi8(v256 a, v256 b) => new v256(Sse2.sub_epi8(a.Lo128, b.Lo128), Sse2.sub_epi8(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sub_epi16(v256 a, v256 b) => new v256(Sse2.sub_epi16(a.Lo128, b.Lo128), Sse2.sub_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sub_epi32(v256 a, v256 b)
            {
                a.SInt0 = unchecked(a.SInt0 - b.SInt0);
                a.SInt1 = unchecked(a.SInt1 - b.SInt1);
                a.SInt2 = unchecked(a.SInt2 - b.SInt2);
                a.SInt3 = unchecked(a.SInt3 - b.SInt3);
                a.SInt4 = unchecked(a.SInt4 - b.SInt4);
                a.SInt5 = unchecked(a.SInt5 - b.SInt5);
                a.SInt6 = unchecked(a.SInt6 - b.SInt6);
                a.SInt7 = unchecked(a.SInt7 - b.SInt7);
                return a;
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sub_epi64(v256 a, v256 b)
            {
                a.ULong0 = unchecked(a.ULong0 - b.ULong0);
                a.ULong1 = unchecked(a.ULong1 - b.ULong1);
                a.ULong2 = unchecked(a.ULong2 - b.ULong2);
                a.ULong3 = unchecked(a.ULong3 - b.ULong3);
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_adds_epi8(v256 a, v256 b) => new v256(Sse2.adds_epi8(a.Lo128, b.Lo128), Sse2.adds_epi8(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_adds_epi16(v256 a, v256 b) => new v256(Sse2.adds_epi16(a.Lo128, b.Lo128), Sse2.adds_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_adds_epu8(v256 a, v256 b) => new v256(Sse2.adds_epu8(a.Lo128, b.Lo128), Sse2.adds_epu8(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_adds_epu16(v256 a, v256 b) => new v256(Sse2.adds_epu16(a.Lo128, b.Lo128), Sse2.adds_epu16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_subs_epi8(v256 a, v256 b) => new v256(Sse2.subs_epi8(a.Lo128, b.Lo128), Sse2.subs_epi8(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_subs_epi16(v256 a, v256 b) => new v256(Sse2.subs_epi16(a.Lo128, b.Lo128), Sse2.subs_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_subs_epu8(v256 a, v256 b) => new v256(Sse2.subs_epu8(a.Lo128, b.Lo128), Sse2.subs_epu8(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_subs_epu16(v256 a, v256 b) => new v256(Sse2.subs_epu16(a.Lo128, b.Lo128), Sse2.subs_epu16(a.Hi128, b.Hi128));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_abs_epi8(v256 a) => new v256(Ssse3.abs_epi8(a.Lo128), Ssse3.abs_epi8(a.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_abs_epi16(v256 a) => new v256(Ssse3.abs_epi16(a.Lo128), Ssse3.abs_epi16(a.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_abs_epi32(v256 a) => new v256(Ssse3.abs_epi32(a.Lo128), Ssse3.abs_epi32(a.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_alignr_epi8(v256 a, v256 b, int imm8) => new v256(Ssse3.alignr_epi8(a.Lo128, b.Lo128, imm8), Ssse3.alignr_epi8(a.Hi128, b.Hi128, imm8));

            // 256-bit bitwise
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_and_si256(v256 a, v256 b)
            {
                a.ULong0 &= b.ULong0;
                a.ULong1 &= b.ULong1;
                a.ULong2 &= b.ULong2;
                a.ULong3 &= b.ULong3;
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_andnot_si256(v256 a, v256 b)
            {
                a.ULong0 = ~a.ULong0 & b.ULong0;
                a.ULong1 = ~a.ULong1 & b.ULong1;
                a.ULong2 = ~a.ULong2 & b.ULong2;
                a.ULong3 = ~a.ULong3 & b.ULong3;
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_or_si256(v256 a, v256 b)
            {
                a.ULong0 |= b.ULong0;
                a.ULong1 |= b.ULong1;
                a.ULong2 |= b.ULong2;
                a.ULong3 |= b.ULong3;
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_xor_si256(v256 a, v256 b)
            {
                a.ULong0 ^= b.ULong0;
                a.ULong1 ^= b.ULong1;
                a.ULong2 ^= b.ULong2;
                a.ULong3 ^= b.ULong3;
                return a;
            }

            // Averages, blends, broadcasts, byte shifts
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_avg_epu8(v256 a, v256 b) => new v256(Sse2.avg_epu8(a.Lo128, b.Lo128), Sse2.avg_epu8(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_avg_epu16(v256 a, v256 b) => new v256(Sse2.avg_epu16(a.Lo128, b.Lo128), Sse2.avg_epu16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_blend_epi16(v256 a, v256 b, int imm8) => new v256(Sse4_1.blend_epi16(a.Lo128, b.Lo128, imm8), Sse4_1.blend_epi16(a.Hi128, b.Hi128, imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_blend_epi32(v256 a, v256 b, int imm8) => new v256(blend_epi32(a.Lo128, b.Lo128, imm8 & 0xF), blend_epi32(a.Hi128, b.Hi128, (imm8 >> 4) & 0xF));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_blendv_epi8(v256 a, v256 b, v256 mask) => new v256(Sse4_1.blendv_epi8(a.Lo128, b.Lo128, mask.Lo128), Sse4_1.blendv_epi8(a.Hi128, b.Hi128, mask.Hi128));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_broadcastb_epi8(v128 a) => new v256(a.Byte0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_broadcastw_epi16(v128 a) => new v256(a.UShort0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_broadcastd_epi32(v128 a) => new v256(a.UInt0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_broadcastq_epi64(v128 a) => new v256(a.ULong0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_broadcastss_ps(v128 a) => new v256(a.Float0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_broadcastsd_pd(v128 a) => new v256(a.Double0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_broadcastsi128_si256(v128 a) => new v256(a, a);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_bslli_epi128(v256 a, int imm8) => new v256(Sse2.bslli_si128(a.Lo128, imm8), Sse2.bslli_si128(a.Hi128, imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_bsrli_epi128(v256 a, int imm8) => new v256(Sse2.bsrli_si128(a.Lo128, imm8), Sse2.bsrli_si128(a.Hi128, imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_slli_si256(v256 a, int imm8) => mm256_bslli_epi128(a, imm8);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_srli_si256(v256 a, int imm8) => mm256_bsrli_epi128(a, imm8);

            // Comparisons
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cmpeq_epi8(v256 a, v256 b) => new v256(Sse2.cmpeq_epi8(a.Lo128, b.Lo128), Sse2.cmpeq_epi8(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cmpeq_epi16(v256 a, v256 b) => new v256(Sse2.cmpeq_epi16(a.Lo128, b.Lo128), Sse2.cmpeq_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cmpeq_epi32(v256 a, v256 b) => new v256(Sse2.cmpeq_epi32(a.Lo128, b.Lo128), Sse2.cmpeq_epi32(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cmpeq_epi64(v256 a, v256 b) => new v256(Sse4_1.cmpeq_epi64(a.Lo128, b.Lo128), Sse4_1.cmpeq_epi64(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cmpgt_epi8(v256 a, v256 b) => new v256(Sse2.cmpgt_epi8(a.Lo128, b.Lo128), Sse2.cmpgt_epi8(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cmpgt_epi16(v256 a, v256 b) => new v256(Sse2.cmpgt_epi16(a.Lo128, b.Lo128), Sse2.cmpgt_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cmpgt_epi32(v256 a, v256 b) => new v256(Sse2.cmpgt_epi32(a.Lo128, b.Lo128), Sse2.cmpgt_epi32(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cmpgt_epi64(v256 a, v256 b) => new v256(Sse4_2.cmpgt_epi64(a.Lo128, b.Lo128), Sse4_2.cmpgt_epi64(a.Hi128, b.Hi128));

            // Widening conversions
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cvtepi8_epi16(v128 a) => new v256(
                (short)a.SByte0, (short)a.SByte1, (short)a.SByte2, (short)a.SByte3,
                (short)a.SByte4, (short)a.SByte5, (short)a.SByte6, (short)a.SByte7,
                (short)a.SByte8, (short)a.SByte9, (short)a.SByte10, (short)a.SByte11,
                (short)a.SByte12, (short)a.SByte13, (short)a.SByte14, (short)a.SByte15);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cvtepi8_epi32(v128 a) => new v256(
                (int)a.SByte0, (int)a.SByte1, (int)a.SByte2, (int)a.SByte3,
                (int)a.SByte4, (int)a.SByte5, (int)a.SByte6, (int)a.SByte7);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cvtepi8_epi64(v128 a) => new v256((long)a.SByte0, (long)a.SByte1, (long)a.SByte2, (long)a.SByte3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cvtepi16_epi32(v128 a) => new v256(
                (int)a.SShort0, (int)a.SShort1, (int)a.SShort2, (int)a.SShort3,
                (int)a.SShort4, (int)a.SShort5, (int)a.SShort6, (int)a.SShort7);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cvtepi16_epi64(v128 a) => new v256((long)a.SShort0, (long)a.SShort1, (long)a.SShort2, (long)a.SShort3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cvtepi32_epi64(v128 a) => new v256((long)a.SInt0, (long)a.SInt1, (long)a.SInt2, (long)a.SInt3);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cvtepu8_epi16(v128 a) => new v256(
                (short)a.Byte0, (short)a.Byte1, (short)a.Byte2, (short)a.Byte3,
                (short)a.Byte4, (short)a.Byte5, (short)a.Byte6, (short)a.Byte7,
                (short)a.Byte8, (short)a.Byte9, (short)a.Byte10, (short)a.Byte11,
                (short)a.Byte12, (short)a.Byte13, (short)a.Byte14, (short)a.Byte15);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cvtepu8_epi32(v128 a) => new v256(
                (int)a.Byte0, (int)a.Byte1, (int)a.Byte2, (int)a.Byte3,
                (int)a.Byte4, (int)a.Byte5, (int)a.Byte6, (int)a.Byte7);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cvtepu8_epi64(v128 a) => new v256((long)a.Byte0, (long)a.Byte1, (long)a.Byte2, (long)a.Byte3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cvtepu16_epi32(v128 a) => new v256(
                (int)a.UShort0, (int)a.UShort1, (int)a.UShort2, (int)a.UShort3,
                (int)a.UShort4, (int)a.UShort5, (int)a.UShort6, (int)a.UShort7);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cvtepu16_epi64(v128 a) => new v256((long)a.UShort0, (long)a.UShort1, (long)a.UShort2, (long)a.UShort3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cvtepu32_epi64(v128 a) => new v256((long)a.UInt0, (long)a.UInt1, (long)a.UInt2, (long)a.UInt3);

            // Scalar extract & insert
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static double mm256_cvtsd_f64(v256 a) => a.Double0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int mm256_cvtsi256_si32(v256 a) => a.SInt0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static long mm256_cvtsi256_si64(v256 a) => a.SLong0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int mm256_extract_epi8(v256 a, int index) => (&a.Byte0)[index & 31];
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int mm256_extract_epi16(v256 a, int index) => (&a.UShort0)[index & 15];
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mm256_extracti128_si256(v256 a, int imm8) => (imm8 & 1) != 0 ? a.Hi128 : a.Lo128;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_inserti128_si256(v256 a, v128 b, int imm8) { if ((imm8 & 1) != 0) a.Hi128 = b; else a.Lo128 = b; return a; }

            // Horizontal add/sub
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_hadd_epi16(v256 a, v256 b) => new v256(Ssse3.hadd_epi16(a.Lo128, b.Lo128), Ssse3.hadd_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_hadd_epi32(v256 a, v256 b) => new v256(Ssse3.hadd_epi32(a.Lo128, b.Lo128), Ssse3.hadd_epi32(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_hadds_epi16(v256 a, v256 b) => new v256(Ssse3.hadds_epi16(a.Lo128, b.Lo128), Ssse3.hadds_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_hsub_epi16(v256 a, v256 b) => new v256(Ssse3.hsub_epi16(a.Lo128, b.Lo128), Ssse3.hsub_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_hsub_epi32(v256 a, v256 b) => new v256(Ssse3.hsub_epi32(a.Lo128, b.Lo128), Ssse3.hsub_epi32(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_hsubs_epi16(v256 a, v256 b) => new v256(Ssse3.hsubs_epi16(a.Lo128, b.Lo128), Ssse3.hsubs_epi16(a.Hi128, b.Hi128));

            // 256-bit gathers
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_i32gather_epi32(void* base_addr, v256 vindex, int scale)
                => new v256(i32gather_epi32(base_addr, vindex.Lo128, scale), i32gather_epi32(base_addr, vindex.Hi128, scale));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_i32gather_ps(void* base_addr, v256 vindex, int scale) => mm256_i32gather_epi32(base_addr, vindex, scale);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_i32gather_epi64(void* base_addr, v128 vindex, int scale)
            {
                byte* b = (byte*)base_addr;
                return new v256(
                    *(long*)(b + (long)vindex.SInt0 * scale),
                    *(long*)(b + (long)vindex.SInt1 * scale),
                    *(long*)(b + (long)vindex.SInt2 * scale),
                    *(long*)(b + (long)vindex.SInt3 * scale));
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_i32gather_pd(void* base_addr, v128 vindex, int scale) => mm256_i32gather_epi64(base_addr, vindex, scale);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mm256_i64gather_epi32(void* base_addr, v256 vindex, int scale)
            {
                byte* b = (byte*)base_addr;
                return new v128(
                    *(int*)(b + vindex.SLong0 * scale),
                    *(int*)(b + vindex.SLong1 * scale),
                    *(int*)(b + vindex.SLong2 * scale),
                    *(int*)(b + vindex.SLong3 * scale));
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mm256_i64gather_ps(void* base_addr, v256 vindex, int scale) => mm256_i64gather_epi32(base_addr, vindex, scale);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_i64gather_epi64(void* base_addr, v256 vindex, int scale)
                => new v256(i64gather_epi64(base_addr, vindex.Lo128, scale), i64gather_epi64(base_addr, vindex.Hi128, scale));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_i64gather_pd(void* base_addr, v256 vindex, int scale) => mm256_i64gather_epi64(base_addr, vindex, scale);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_mask_i32gather_epi32(v256 src, void* base_addr, v256 vindex, v256 mask, int scale)
                => new v256(mask_i32gather_epi32(src.Lo128, base_addr, vindex.Lo128, mask.Lo128, scale), mask_i32gather_epi32(src.Hi128, base_addr, vindex.Hi128, mask.Hi128, scale));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_mask_i32gather_ps(v256 src, void* base_addr, v256 vindex, v256 mask, int scale) => mm256_mask_i32gather_epi32(src, base_addr, vindex, mask, scale);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_mask_i32gather_epi64(v256 src, void* base_addr, v128 vindex, v256 mask, int scale)
            {
                byte* b = (byte*)base_addr;
                return new v256(
                    mask.SLong0 < 0 ? *(long*)(b + (long)vindex.SInt0 * scale) : src.SLong0,
                    mask.SLong1 < 0 ? *(long*)(b + (long)vindex.SInt1 * scale) : src.SLong1,
                    mask.SLong2 < 0 ? *(long*)(b + (long)vindex.SInt2 * scale) : src.SLong2,
                    mask.SLong3 < 0 ? *(long*)(b + (long)vindex.SInt3 * scale) : src.SLong3);
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_mask_i32gather_pd(v256 src, void* base_addr, v128 vindex, v256 mask, int scale) => mm256_mask_i32gather_epi64(src, base_addr, vindex, mask, scale);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mm256_mask_i64gather_epi32(v128 src, void* base_addr, v256 vindex, v128 mask, int scale)
            {
                byte* b = (byte*)base_addr;
                return new v128(
                    mask.SInt0 < 0 ? *(int*)(b + vindex.SLong0 * scale) : src.SInt0,
                    mask.SInt1 < 0 ? *(int*)(b + vindex.SLong1 * scale) : src.SInt1,
                    mask.SInt2 < 0 ? *(int*)(b + vindex.SLong2 * scale) : src.SInt2,
                    mask.SInt3 < 0 ? *(int*)(b + vindex.SLong3 * scale) : src.SInt3);
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mm256_mask_i64gather_ps(v128 src, void* base_addr, v256 vindex, v128 mask, int scale) => mm256_mask_i64gather_epi32(src, base_addr, vindex, mask, scale);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_mask_i64gather_epi64(v256 src, void* base_addr, v256 vindex, v256 mask, int scale)
                => new v256(mask_i64gather_epi64(src.Lo128, base_addr, vindex.Lo128, mask.Lo128, scale), mask_i64gather_epi64(src.Hi128, base_addr, vindex.Hi128, mask.Hi128, scale));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_mask_i64gather_pd(v256 src, void* base_addr, v256 vindex, v256 mask, int scale) => mm256_mask_i64gather_epi64(src, base_addr, vindex, mask, scale);

            // 256-bit maskload / maskstore / stream_load
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_maskload_epi32(void* mem_addr, v256 mask)
            {
                int* p = (int*)mem_addr;
                return new v256(maskload_epi32(p, mask.Lo128), maskload_epi32(p + 4, mask.Hi128));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_maskload_epi64(void* mem_addr, v256 mask)
            {
                long* p = (long*)mem_addr;
                return new v256(maskload_epi64(p, mask.Lo128), maskload_epi64(p + 2, mask.Hi128));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void mm256_maskstore_epi32(void* mem_addr, v256 mask, v256 a)
            {
                int* p = (int*)mem_addr;
                maskstore_epi32(p, mask.Lo128, a.Lo128);
                maskstore_epi32(p + 4, mask.Hi128, a.Hi128);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void mm256_maskstore_epi64(void* mem_addr, v256 mask, v256 a)
            {
                long* p = (long*)mem_addr;
                maskstore_epi64(p, mask.Lo128, a.Lo128);
                maskstore_epi64(p + 2, mask.Hi128, a.Hi128);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_stream_load_si256(void* mem_addr) => *(v256*)(mem_addr);

            // Min / Max / Movemask / Multiply / Pack / SAD
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_max_epi8(v256 a, v256 b) => new v256(Sse4_1.max_epi8(a.Lo128, b.Lo128), Sse4_1.max_epi8(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_max_epi16(v256 a, v256 b) => new v256(Sse2.max_epi16(a.Lo128, b.Lo128), Sse2.max_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_max_epi32(v256 a, v256 b) => new v256(Sse4_1.max_epi32(a.Lo128, b.Lo128), Sse4_1.max_epi32(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_max_epu8(v256 a, v256 b) => new v256(Sse2.max_epu8(a.Lo128, b.Lo128), Sse2.max_epu8(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_max_epu16(v256 a, v256 b) => new v256(Sse4_1.max_epu16(a.Lo128, b.Lo128), Sse4_1.max_epu16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_max_epu32(v256 a, v256 b) => new v256(Sse4_1.max_epu32(a.Lo128, b.Lo128), Sse4_1.max_epu32(a.Hi128, b.Hi128));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_min_epi8(v256 a, v256 b) => new v256(Sse4_1.min_epi8(a.Lo128, b.Lo128), Sse4_1.min_epi8(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_min_epi16(v256 a, v256 b) => new v256(Sse2.min_epi16(a.Lo128, b.Lo128), Sse2.min_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_min_epi32(v256 a, v256 b) => new v256(Sse4_1.min_epi32(a.Lo128, b.Lo128), Sse4_1.min_epi32(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_min_epu8(v256 a, v256 b) => new v256(Sse2.min_epu8(a.Lo128, b.Lo128), Sse2.min_epu8(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_min_epu16(v256 a, v256 b) => new v256(Sse4_1.min_epu16(a.Lo128, b.Lo128), Sse4_1.min_epu16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_min_epu32(v256 a, v256 b) => new v256(Sse4_1.min_epu32(a.Lo128, b.Lo128), Sse4_1.min_epu32(a.Hi128, b.Hi128));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int mm256_movemask_epi8(v256 a) => Sse2.movemask_epi8(a.Lo128) | (Sse2.movemask_epi8(a.Hi128) << 16);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_madd_epi16(v256 a, v256 b) => new v256(Sse2.madd_epi16(a.Lo128, b.Lo128), Sse2.madd_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_maddubs_epi16(v256 a, v256 b) => new v256(Ssse3.maddubs_epi16(a.Lo128, b.Lo128), Ssse3.maddubs_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_mpsadbw_epu8(v256 a, v256 b, int imm8) => new v256(Sse4_1.mpsadbw_epu8(a.Lo128, b.Lo128, imm8 & 7), Sse4_1.mpsadbw_epu8(a.Hi128, b.Hi128, (imm8 >> 3) & 7));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_mul_epi32(v256 a, v256 b) => new v256(Sse4_1.mul_epi32(a.Lo128, b.Lo128), Sse4_1.mul_epi32(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_mul_epu32(v256 a, v256 b)
            {
                return new v256(Sse2.mul_epu32(a.Lo128, b.Lo128), Sse2.mul_epu32(a.Hi128, b.Hi128));
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_mulhi_epi16(v256 a, v256 b) => new v256(Sse2.mulhi_epi16(a.Lo128, b.Lo128), Sse2.mulhi_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_mulhi_epu16(v256 a, v256 b) => new v256(Sse2.mulhi_epu16(a.Lo128, b.Lo128), Sse2.mulhi_epu16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_mulhrs_epi16(v256 a, v256 b) => new v256(Ssse3.mulhrs_epi16(a.Lo128, b.Lo128), Ssse3.mulhrs_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_mullo_epi16(v256 a, v256 b) => new v256(Sse2.mullo_epi16(a.Lo128, b.Lo128), Sse2.mullo_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_mullo_epi32(v256 a, v256 b) => new v256(Sse4_1.mullo_epi32(a.Lo128, b.Lo128), Sse4_1.mullo_epi32(a.Hi128, b.Hi128));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_packs_epi16(v256 a, v256 b) => new v256(Sse2.packs_epi16(a.Lo128, b.Lo128), Sse2.packs_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_packs_epi32(v256 a, v256 b) => new v256(Sse2.packs_epi32(a.Lo128, b.Lo128), Sse2.packs_epi32(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_packus_epi16(v256 a, v256 b) => new v256(Sse2.packus_epi16(a.Lo128, b.Lo128), Sse2.packus_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_packus_epi32(v256 a, v256 b) => new v256(Sse4_1.packus_epi32(a.Lo128, b.Lo128), Sse4_1.packus_epi32(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sad_epu8(v256 a, v256 b) => new v256(Sse2.sad_epu8(a.Lo128, b.Lo128), Sse2.sad_epu8(a.Hi128, b.Hi128));

            // Permutes, shuffles, sign, unpacks
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_permute2x128_si256(v256 a, v256 b, int imm8)
                => new v256(Avx.SelectLane128(a, b, imm8), Avx.SelectLane128(a, b, imm8 >> 4));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_permute4x64_epi64(v256 a, int imm8)
            {
                long* p = &a.SLong0;
                return new v256(p[imm8 & 3], p[(imm8 >> 2) & 3], p[(imm8 >> 4) & 3], p[(imm8 >> 6) & 3]);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_permute4x64_pd(v256 a, int imm8) => mm256_permute4x64_epi64(a, imm8);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_permutevar8x32_epi32(v256 a, v256 idx)
            {
                int* pa = &a.SInt0;
                int* pi = &idx.SInt0;
                return new v256(pa[pi[0] & 7], pa[pi[1] & 7], pa[pi[2] & 7], pa[pi[3] & 7], pa[pi[4] & 7], pa[pi[5] & 7], pa[pi[6] & 7], pa[pi[7] & 7]);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_permutevar8x32_ps(v256 a, v256 idx) => mm256_permutevar8x32_epi32(a, idx);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_shuffle_epi8(v256 a, v256 b) => new v256(Ssse3.shuffle_epi8(a.Lo128, b.Lo128), Ssse3.shuffle_epi8(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_shuffle_epi32(v256 a, int imm8) => new v256(Sse2.shuffle_epi32(a.Lo128, imm8), Sse2.shuffle_epi32(a.Hi128, imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_shufflelo_epi16(v256 a, int imm8) => new v256(Sse2.shufflelo_epi16(a.Lo128, imm8), Sse2.shufflelo_epi16(a.Hi128, imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_shufflehi_epi16(v256 a, int imm8) => new v256(Sse2.shufflehi_epi16(a.Lo128, imm8), Sse2.shufflehi_epi16(a.Hi128, imm8));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sign_epi8(v256 a, v256 b) => new v256(Ssse3.sign_epi8(a.Lo128, b.Lo128), Ssse3.sign_epi8(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sign_epi16(v256 a, v256 b) => new v256(Ssse3.sign_epi16(a.Lo128, b.Lo128), Ssse3.sign_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sign_epi32(v256 a, v256 b) => new v256(Ssse3.sign_epi32(a.Lo128, b.Lo128), Ssse3.sign_epi32(a.Hi128, b.Hi128));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_unpacklo_epi8(v256 a, v256 b) => new v256(Sse2.unpacklo_epi8(a.Lo128, b.Lo128), Sse2.unpacklo_epi8(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_unpackhi_epi8(v256 a, v256 b) => new v256(Sse2.unpackhi_epi8(a.Lo128, b.Lo128), Sse2.unpackhi_epi8(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_unpacklo_epi16(v256 a, v256 b) => new v256(Sse2.unpacklo_epi16(a.Lo128, b.Lo128), Sse2.unpacklo_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_unpackhi_epi16(v256 a, v256 b) => new v256(Sse2.unpackhi_epi16(a.Lo128, b.Lo128), Sse2.unpackhi_epi16(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_unpacklo_epi32(v256 a, v256 b) => new v256(Sse2.unpacklo_epi32(a.Lo128, b.Lo128), Sse2.unpacklo_epi32(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_unpackhi_epi32(v256 a, v256 b) => new v256(Sse2.unpackhi_epi32(a.Lo128, b.Lo128), Sse2.unpackhi_epi32(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_unpacklo_epi64(v256 a, v256 b) => new v256(Sse2.unpacklo_epi64(a.Lo128, b.Lo128), Sse2.unpacklo_epi64(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_unpackhi_epi64(v256 a, v256 b) => new v256(Sse2.unpackhi_epi64(a.Lo128, b.Lo128), Sse2.unpackhi_epi64(a.Hi128, b.Hi128));

            // 256-bit shifts
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_slli_epi16(v256 a, int imm8) => new v256(Sse2.slli_epi16(a.Lo128, imm8), Sse2.slli_epi16(a.Hi128, imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_slli_epi32(v256 a, int imm8) => new v256(Sse2.slli_epi32(a.Lo128, imm8), Sse2.slli_epi32(a.Hi128, imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_slli_epi64(v256 a, int imm8) => new v256(Sse2.slli_epi64(a.Lo128, imm8), Sse2.slli_epi64(a.Hi128, imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sll_epi16(v256 a, v128 count) => new v256(Sse2.sll_epi16(a.Lo128, count), Sse2.sll_epi16(a.Hi128, count));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sll_epi32(v256 a, v128 count) => new v256(Sse2.sll_epi32(a.Lo128, count), Sse2.sll_epi32(a.Hi128, count));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sll_epi64(v256 a, v128 count) => new v256(Sse2.sll_epi64(a.Lo128, count), Sse2.sll_epi64(a.Hi128, count));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sllv_epi32(v256 a, v256 count) => new v256(sllv_epi32(a.Lo128, count.Lo128), sllv_epi32(a.Hi128, count.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sllv_epi64(v256 a, v256 count) => new v256(sllv_epi64(a.Lo128, count.Lo128), sllv_epi64(a.Hi128, count.Hi128));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_srli_epi16(v256 a, int imm8) => new v256(Sse2.srli_epi16(a.Lo128, imm8), Sse2.srli_epi16(a.Hi128, imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_srli_epi32(v256 a, int imm8) => new v256(Sse2.srli_epi32(a.Lo128, imm8), Sse2.srli_epi32(a.Hi128, imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_srli_epi64(v256 a, int imm8) => new v256(Sse2.srli_epi64(a.Lo128, imm8), Sse2.srli_epi64(a.Hi128, imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_srl_epi16(v256 a, v128 count) => new v256(Sse2.srl_epi16(a.Lo128, count), Sse2.srl_epi16(a.Hi128, count));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_srl_epi32(v256 a, v128 count) => new v256(Sse2.srl_epi32(a.Lo128, count), Sse2.srl_epi32(a.Hi128, count));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_srl_epi64(v256 a, v128 count) => new v256(Sse2.srl_epi64(a.Lo128, count), Sse2.srl_epi64(a.Hi128, count));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_srlv_epi32(v256 a, v256 count) => new v256(srlv_epi32(a.Lo128, count.Lo128), srlv_epi32(a.Hi128, count.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_srlv_epi64(v256 a, v256 count) => new v256(srlv_epi64(a.Lo128, count.Lo128), srlv_epi64(a.Hi128, count.Hi128));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_srai_epi16(v256 a, int imm8) => new v256(Sse2.srai_epi16(a.Lo128, imm8), Sse2.srai_epi16(a.Hi128, imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_srai_epi32(v256 a, int imm8) => new v256(Sse2.srai_epi32(a.Lo128, imm8), Sse2.srai_epi32(a.Hi128, imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sra_epi16(v256 a, v128 count) => new v256(Sse2.sra_epi16(a.Lo128, count), Sse2.sra_epi16(a.Hi128, count));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sra_epi32(v256 a, v128 count) => new v256(Sse2.sra_epi32(a.Lo128, count), Sse2.sra_epi32(a.Hi128, count));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_srav_epi32(v256 a, v256 count) => new v256(srav_epi32(a.Lo128, count.Lo128), srav_epi32(a.Hi128, count.Hi128));
        }
    }
}
