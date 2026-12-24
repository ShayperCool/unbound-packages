// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.CompilerServices;

namespace Unity.Burst.Intrinsics
{
    public static unsafe partial class X86
    {
        public static class Avx
        {
            public enum CMP
            {
                EQ_OQ = 0,
                LT_OS = 1,
                LE_OS = 2,
                UNORD_Q = 3,
                NEQ_UQ = 4,
                NLT_US = 5,
                NLE_US = 6,
                ORD_Q = 7,
                EQ_UQ = 8,
                NGE_US = 9,
                NGT_US = 10,
                FALSE_OQ = 11,
                NEQ_OQ = 12,
                GE_OS = 13,
                GT_OS = 14,
                TRUE_UQ = 15,
                EQ_OS = 16,
                LT_OQ = 17,
                LE_OQ = 18,
                UNORD_S = 19,
                NEQ_US = 20,
                NLT_UQ = 21,
                NLE_UQ = 22,
                ORD_S = 23,
                EQ_US = 24,
                NGE_UQ = 25,
                NGT_UQ = 26,
                FALSE_OS = 27,
                NEQ_OS = 28,
                GE_OQ = 29,
                GT_OQ = 30,
                TRUE_US = 31
            }

            public static bool IsAvxSupported => false;

            // 128-bit AVX ops
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 broadcast_ss(void* ptr) => new v128(*(float*)(ptr));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmp_ps(v128 a, v128 b, int imm8) => new v128(
                EvalFloatCmp(a.Float0, b.Float0, imm8) ? 0xFFFFFFFFu : 0u,
                EvalFloatCmp(a.Float1, b.Float1, imm8) ? 0xFFFFFFFFu : 0u,
                EvalFloatCmp(a.Float2, b.Float2, imm8) ? 0xFFFFFFFFu : 0u,
                EvalFloatCmp(a.Float3, b.Float3, imm8) ? 0xFFFFFFFFu : 0u);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmp_ss(v128 a, v128 b, int imm8) { a.UInt0 = EvalFloatCmp(a.Float0, b.Float0, imm8) ? 0xFFFFFFFFu : 0u; return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmp_pd(v128 a, v128 b, int imm8) => new v128(
                EvalFloatCmp(a.Double0, b.Double0, imm8) ? ulong.MaxValue : 0UL,
                EvalFloatCmp(a.Double1, b.Double1, imm8) ? ulong.MaxValue : 0UL);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmp_sd(v128 a, v128 b, int imm8) { a.ULong0 = EvalFloatCmp(a.Double0, b.Double0, imm8) ? ulong.MaxValue : 0UL; return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 maskload_ps(void* mem_addr, v128 mask)
            {
                float* src = (float*)mem_addr;
                return new v128(
                    mask.SInt0 < 0 ? src[0] : 0f,
                    mask.SInt1 < 0 ? src[1] : 0f,
                    mask.SInt2 < 0 ? src[2] : 0f,
                    mask.SInt3 < 0 ? src[3] : 0f);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 maskload_pd(void* mem_addr, v128 mask)
            {
                double* src = (double*)mem_addr;
                return new v128(mask.SLong0 < 0 ? src[0] : 0.0, mask.SLong1 < 0 ? src[1] : 0.0);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void maskstore_ps(void* mem_addr, v128 mask, v128 a)
            {
                float* dst = (float*)mem_addr;
                if (mask.SInt0 < 0) dst[0] = a.Float0;
                if (mask.SInt1 < 0) dst[1] = a.Float1;
                if (mask.SInt2 < 0) dst[2] = a.Float2;
                if (mask.SInt3 < 0) dst[3] = a.Float3;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void maskstore_pd(void* mem_addr, v128 mask, v128 a)
            {
                double* dst = (double*)mem_addr;
                if (mask.SLong0 < 0) dst[0] = a.Double0;
                if (mask.SLong1 < 0) dst[1] = a.Double1;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 permute_pd(v128 a, int imm8) => new v128((imm8 & 1) != 0 ? a.Double1 : a.Double0, (imm8 & 2) != 0 ? a.Double1 : a.Double0);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 permute_ps(v128 a, int imm8)
            {
                float* p = &a.Float0;
                return new v128(p[imm8 & 3], p[(imm8 >> 2) & 3], p[(imm8 >> 4) & 3], p[(imm8 >> 6) & 3]);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 permutevar_pd(v128 a, v128 b) => new v128(((b.ULong0 >> 1) & 1UL) != 0 ? a.Double1 : a.Double0, ((b.ULong1 >> 1) & 1UL) != 0 ? a.Double1 : a.Double0);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 permutevar_ps(v128 a, v128 b)
            {
                float* p = &a.Float0;
                return new v128(p[b.UInt0 & 3], p[b.UInt1 & 3], p[b.UInt2 & 3], p[b.UInt3 & 3]);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int testz_ps(v128 a, v128 b) => ((Sse.movemask_ps(a) & Sse.movemask_ps(b)) == 0) ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int testc_ps(v128 a, v128 b) => (((~Sse.movemask_ps(a)) & Sse.movemask_ps(b)) == 0) ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int testnzc_ps(v128 a, v128 b) => (testz_ps(a, b) == 0 && testc_ps(a, b) == 0) ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int testz_pd(v128 a, v128 b) => ((Sse2.movemask_pd(a) & Sse2.movemask_pd(b)) == 0) ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int testc_pd(v128 a, v128 b) => (((~Sse2.movemask_pd(a)) & Sse2.movemask_pd(b)) == 0) ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int testnzc_pd(v128 a, v128 b) => (testz_pd(a, b) == 0 && testc_pd(a, b) == 0) ? 1 : 0;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 undefined_ps() => default;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 undefined_pd() => default;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 undefined_si128() => default;

            // 256-bit arithmetic
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_add_ps(v256 a, v256 b)
            {
                return new v256(Sse.add_ps(a.Lo128, b.Lo128), Sse.add_ps(a.Hi128, b.Hi128));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_add_pd(v256 a, v256 b)
            {
                return new v256(Sse2.add_pd(a.Lo128, b.Lo128), Sse2.add_pd(a.Hi128, b.Hi128));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sub_ps(v256 a, v256 b)
            {
                return new v256(Sse.sub_ps(a.Lo128, b.Lo128), Sse.sub_ps(a.Hi128, b.Hi128));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sub_pd(v256 a, v256 b)
            {
                return new v256(Sse2.sub_pd(a.Lo128, b.Lo128), Sse2.sub_pd(a.Hi128, b.Hi128));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_mul_ps(v256 a, v256 b)
            {
                return new v256(Sse.mul_ps(a.Lo128, b.Lo128), Sse.mul_ps(a.Hi128, b.Hi128));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_mul_pd(v256 a, v256 b)
            {
                return new v256(Sse2.mul_pd(a.Lo128, b.Lo128), Sse2.mul_pd(a.Hi128, b.Hi128));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_div_ps(v256 a, v256 b) => new v256(Sse.div_ps(a.Lo128, b.Lo128), Sse.div_ps(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_div_pd(v256 a, v256 b) => new v256(Sse2.div_pd(a.Lo128, b.Lo128), Sse2.div_pd(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sqrt_ps(v256 a) => new v256(Sse.sqrt_ps(a.Lo128), Sse.sqrt_ps(a.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_sqrt_pd(v256 a) => new v256(Sse2.sqrt_pd(a.Lo128), Sse2.sqrt_pd(a.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_rcp_ps(v256 a) => new v256(Sse.rcp_ps(a.Lo128), Sse.rcp_ps(a.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_rsqrt_ps(v256 a) => new v256(Sse.rsqrt_ps(a.Lo128), Sse.rsqrt_ps(a.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_min_ps(v256 a, v256 b) => new v256(Sse.min_ps(a.Lo128, b.Lo128), Sse.min_ps(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_min_pd(v256 a, v256 b) => new v256(Sse2.min_pd(a.Lo128, b.Lo128), Sse2.min_pd(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_max_ps(v256 a, v256 b) => new v256(Sse.max_ps(a.Lo128, b.Lo128), Sse.max_ps(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_max_pd(v256 a, v256 b) => new v256(Sse2.max_pd(a.Lo128, b.Lo128), Sse2.max_pd(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_addsub_ps(v256 a, v256 b) => new v256(Sse3.addsub_ps(a.Lo128, b.Lo128), Sse3.addsub_ps(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_addsub_pd(v256 a, v256 b) => new v256(Sse3.addsub_pd(a.Lo128, b.Lo128), Sse3.addsub_pd(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_hadd_ps(v256 a, v256 b) => new v256(Sse3.hadd_ps(a.Lo128, b.Lo128), Sse3.hadd_ps(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_hadd_pd(v256 a, v256 b) => new v256(Sse3.hadd_pd(a.Lo128, b.Lo128), Sse3.hadd_pd(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_hsub_ps(v256 a, v256 b) => new v256(Sse3.hsub_ps(a.Lo128, b.Lo128), Sse3.hsub_ps(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_hsub_pd(v256 a, v256 b) => new v256(Sse3.hsub_pd(a.Lo128, b.Lo128), Sse3.hsub_pd(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_dp_ps(v256 a, v256 b, int imm8) => new v256(Sse4_1.dp_ps(a.Lo128, b.Lo128, imm8), Sse4_1.dp_ps(a.Hi128, b.Hi128, imm8));

            // 256-bit bitwise
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_and_ps(v256 a, v256 b) => new v256(a.ULong0 & b.ULong0, a.ULong1 & b.ULong1, a.ULong2 & b.ULong2, a.ULong3 & b.ULong3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_and_pd(v256 a, v256 b) => mm256_and_ps(a, b);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_andnot_ps(v256 a, v256 b) => new v256(~a.ULong0 & b.ULong0, ~a.ULong1 & b.ULong1, ~a.ULong2 & b.ULong2, ~a.ULong3 & b.ULong3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_andnot_pd(v256 a, v256 b) => mm256_andnot_ps(a, b);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_or_ps(v256 a, v256 b) => new v256(a.ULong0 | b.ULong0, a.ULong1 | b.ULong1, a.ULong2 | b.ULong2, a.ULong3 | b.ULong3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_or_pd(v256 a, v256 b) => mm256_or_ps(a, b);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_xor_ps(v256 a, v256 b) => new v256(a.ULong0 ^ b.ULong0, a.ULong1 ^ b.ULong1, a.ULong2 ^ b.ULong2, a.ULong3 ^ b.ULong3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_xor_pd(v256 a, v256 b) => mm256_xor_ps(a, b);

            // 256-bit blends, rounding, comparisons
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_blend_ps(v256 a, v256 b, int imm8) => new v256(Sse4_1.blend_ps(a.Lo128, b.Lo128, imm8 & 0xF), Sse4_1.blend_ps(a.Hi128, b.Hi128, (imm8 >> 4) & 0xF));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_blend_pd(v256 a, v256 b, int imm8) => new v256(Sse4_1.blend_pd(a.Lo128, b.Lo128, imm8 & 3), Sse4_1.blend_pd(a.Hi128, b.Hi128, (imm8 >> 2) & 3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_blendv_ps(v256 a, v256 b, v256 mask) => new v256(Sse4_1.blendv_ps(a.Lo128, b.Lo128, mask.Lo128), Sse4_1.blendv_ps(a.Hi128, b.Hi128, mask.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_blendv_pd(v256 a, v256 b, v256 mask) => new v256(Sse4_1.blendv_pd(a.Lo128, b.Lo128, mask.Lo128), Sse4_1.blendv_pd(a.Hi128, b.Hi128, mask.Hi128));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_ceil_ps(v256 val) => new v256(Sse4_1.ceil_ps(val.Lo128), Sse4_1.ceil_ps(val.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_ceil_pd(v256 val) => new v256(Sse4_1.ceil_pd(val.Lo128), Sse4_1.ceil_pd(val.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_floor_ps(v256 val) => new v256(Sse4_1.floor_ps(val.Lo128), Sse4_1.floor_ps(val.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_floor_pd(v256 val) => new v256(Sse4_1.floor_pd(val.Lo128), Sse4_1.floor_pd(val.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_round_ps(v256 a, int rounding) => new v256(Sse4_1.round_ps(a.Lo128, rounding), Sse4_1.round_ps(a.Hi128, rounding));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_round_pd(v256 a, int rounding) => new v256(Sse4_1.round_pd(a.Lo128, rounding), Sse4_1.round_pd(a.Hi128, rounding));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cmp_ps(v256 a, v256 b, int imm8) => new v256(cmp_ps(a.Lo128, b.Lo128, imm8), cmp_ps(a.Hi128, b.Hi128, imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cmp_pd(v256 a, v256 b, int imm8) => new v256(cmp_pd(a.Lo128, b.Lo128, imm8), cmp_pd(a.Hi128, b.Hi128, imm8));

            // Broadcasts & casts
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_broadcast_ss(void* ptr) => new v256(*(float*)(ptr));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_broadcast_sd(void* ptr) => new v256(*(double*)(ptr));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_broadcast_ps(void* ptr) { v128 v = *(v128*)(ptr); return new v256(v, v); }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_broadcast_pd(void* ptr) { v128 v = *(v128*)(ptr); return new v256(v, v); }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_castpd_ps(v256 a) => a;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_castpd_si256(v256 a) => a;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_castps_pd(v256 a) => a;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_castps_si256(v256 a) => a;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_castsi256_ps(v256 a) => a;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_castsi256_pd(v256 a) => a;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mm256_castps256_ps128(v256 a) => a.Lo128;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mm256_castpd256_pd128(v256 a) => a.Lo128;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mm256_castsi256_si128(v256 a) => a.Lo128;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_castps128_ps256(v128 a) => new v256(a, default);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_castpd128_pd256(v128 a) => new v256(a, default);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_castsi128_si256(v128 a) => new v256(a, default);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_zextps128_ps256(v128 a) => new v256(a, default);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_zextpd128_pd256(v128 a) => new v256(a, default);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_zextsi128_si256(v128 a) => new v256(a, default);

            // Conversions
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cvtepi32_pd(v128 a) => new v256((double)a.SInt0, (double)a.SInt1, (double)a.SInt2, (double)a.SInt3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cvtepi32_ps(v256 a) => new v256(Sse2.cvtepi32_ps(a.Lo128), Sse2.cvtepi32_ps(a.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mm256_cvtpd_epi32(v256 a) => new v128(RoundToInt32(a.Double0), RoundToInt32(a.Double1), RoundToInt32(a.Double2), RoundToInt32(a.Double3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mm256_cvtpd_ps(v256 a) => new v128((float)a.Double0, (float)a.Double1, (float)a.Double2, (float)a.Double3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cvtps_epi32(v256 a) => new v256(Sse2.cvtps_epi32(a.Lo128), Sse2.cvtps_epi32(a.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cvtps_pd(v128 a) => new v256((double)a.Float0, (double)a.Float1, (double)a.Float2, (double)a.Float3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static float mm256_cvtss_f32(v256 a) => a.Float0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mm256_cvttpd_epi32(v256 a) => new v128(TruncToInt32(a.Double0), TruncToInt32(a.Double1), TruncToInt32(a.Double2), TruncToInt32(a.Double3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_cvttps_epi32(v256 a) => new v256(Sse2.cvttps_epi32(a.Lo128), Sse2.cvttps_epi32(a.Hi128));

            // Extract & insert
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int mm256_extract_epi32(v256 a, int index) => (&a.SInt0)[index & 7];
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static long mm256_extract_epi64(v256 a, int index) => (&a.SLong0)[index & 3];
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mm256_extractf128_ps(v256 a, int imm8) => (imm8 & 1) != 0 ? a.Hi128 : a.Lo128;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mm256_extractf128_pd(v256 a, int imm8) => (imm8 & 1) != 0 ? a.Hi128 : a.Lo128;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mm256_extractf128_si256(v256 a, int imm8) => (imm8 & 1) != 0 ? a.Hi128 : a.Lo128;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_insert_epi8(v256 a, int i, int index) { (&a.Byte0)[index & 31] = (byte)i; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_insert_epi16(v256 a, int i, int index) { (&a.UShort0)[index & 15] = (ushort)i; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_insert_epi32(v256 a, int i, int index) { (&a.SInt0)[index & 7] = i; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_insert_epi64(v256 a, long i, int index) { (&a.SLong0)[index & 3] = i; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_insertf128_ps(v256 a, v128 b, int imm8) { if ((imm8 & 1) != 0) a.Hi128 = b; else a.Lo128 = b; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_insertf128_pd(v256 a, v128 b, int imm8) { if ((imm8 & 1) != 0) a.Hi128 = b; else a.Lo128 = b; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_insertf128_si256(v256 a, v128 b, int imm8) { if ((imm8 & 1) != 0) a.Hi128 = b; else a.Lo128 = b; return a; }

            // Loads & stores
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_load_ps(void* ptr) => *(v256*)(ptr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_load_pd(void* ptr) => *(v256*)(ptr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_load_si256(void* ptr) => *(v256*)(ptr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_loadu_ps(void* ptr) => *(v256*)(ptr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_loadu_pd(void* ptr) => *(v256*)(ptr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_loadu_si256(void* ptr) => *(v256*)(ptr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_lddqu_si256(void* mem_addr) => *(v256*)(mem_addr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_loadu2_m128(void* hiaddr, void* loaddr) => new v256(*(v128*)(loaddr), *(v128*)(hiaddr));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_loadu2_m128d(void* hiaddr, void* loaddr) => new v256(*(v128*)(loaddr), *(v128*)(hiaddr));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_loadu2_m128i(void* hiaddr, void* loaddr) => new v256(*(v128*)(loaddr), *(v128*)(hiaddr));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_maskload_ps(void* mem_addr, v256 mask)
            {
                float* p = (float*)mem_addr;
                return new v256(maskload_ps(p, mask.Lo128), maskload_ps(p + 4, mask.Hi128));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_maskload_pd(void* mem_addr, v256 mask)
            {
                double* p = (double*)mem_addr;
                return new v256(maskload_pd(p, mask.Lo128), maskload_pd(p + 2, mask.Hi128));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void mm256_maskstore_ps(void* mem_addr, v256 mask, v256 a)
            {
                float* p = (float*)mem_addr;
                maskstore_ps(p, mask.Lo128, a.Lo128);
                maskstore_ps(p + 4, mask.Hi128, a.Hi128);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void mm256_maskstore_pd(void* mem_addr, v256 mask, v256 a)
            {
                double* p = (double*)mem_addr;
                maskstore_pd(p, mask.Lo128, a.Lo128);
                maskstore_pd(p + 2, mask.Hi128, a.Hi128);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void mm256_store_ps(void* ptr, v256 val) => *(v256*)ptr = val;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void mm256_store_pd(void* ptr, v256 a) => *(v256*)ptr = a;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void mm256_store_si256(void* ptr, v256 v) => *(v256*)ptr = v;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void mm256_storeu_ps(void* ptr, v256 a) => *(v256*)ptr = a;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void mm256_storeu_pd(void* ptr, v256 a) => *(v256*)ptr = a;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void mm256_storeu_si256(void* ptr, v256 v) => *(v256*)ptr = v;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void mm256_stream_ps(void* mem_addr, v256 a) => *(v256*)mem_addr = a;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void mm256_stream_pd(void* mem_addr, v256 a) => *(v256*)mem_addr = a;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void mm256_stream_si256(void* mem_addr, v256 a) => *(v256*)mem_addr = a;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void mm256_storeu2_m128(void* hiaddr, void* loaddr, v256 val) { *(v128*)loaddr = val.Lo128; *(v128*)hiaddr = val.Hi128; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void mm256_storeu2_m128d(void* hiaddr, void* loaddr, v256 val) { *(v128*)loaddr = val.Lo128; *(v128*)hiaddr = val.Hi128; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void mm256_storeu2_m128i(void* hiaddr, void* loaddr, v256 val) { *(v128*)loaddr = val.Lo128; *(v128*)hiaddr = val.Hi128; }

            // Moves, movemask, permutes, shuffles, unpacks
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_movedup_pd(v256 a) => new v256(Sse3.movedup_pd(a.Lo128), Sse3.movedup_pd(a.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_movehdup_ps(v256 a) => new v256(Sse3.movehdup_ps(a.Lo128), Sse3.movehdup_ps(a.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_moveldup_ps(v256 a) => new v256(Sse3.moveldup_ps(a.Lo128), Sse3.moveldup_ps(a.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int mm256_movemask_ps(v256 a) => Sse.movemask_ps(a.Lo128) | (Sse.movemask_ps(a.Hi128) << 4);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int mm256_movemask_pd(v256 a) => Sse2.movemask_pd(a.Lo128) | (Sse2.movemask_pd(a.Hi128) << 2);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            internal static v128 SelectLane128(v256 a, v256 b, int ctrl)
            {
                if ((ctrl & 0x8) != 0) return default;
                return (ctrl & 0x3) switch
                {
                    0 => a.Lo128,
                    1 => a.Hi128,
                    2 => b.Lo128,
                    _ => b.Hi128
                };
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_permute2f128_ps(v256 a, v256 b, int imm8) => new v256(SelectLane128(a, b, imm8), SelectLane128(a, b, imm8 >> 4));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_permute2f128_pd(v256 a, v256 b, int imm8) => new v256(SelectLane128(a, b, imm8), SelectLane128(a, b, imm8 >> 4));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_permute2f128_si256(v256 a, v256 b, int imm8) => new v256(SelectLane128(a, b, imm8), SelectLane128(a, b, imm8 >> 4));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_permute_ps(v256 a, int imm8) => new v256(permute_ps(a.Lo128, imm8), permute_ps(a.Hi128, imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_permute_pd(v256 a, int imm8) => new v256(permute_pd(a.Lo128, imm8 & 3), permute_pd(a.Hi128, (imm8 >> 2) & 3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_permutevar_ps(v256 a, v256 b) => new v256(permutevar_ps(a.Lo128, b.Lo128), permutevar_ps(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_permutevar_pd(v256 a, v256 b) => new v256(permutevar_pd(a.Lo128, b.Lo128), permutevar_pd(a.Hi128, b.Hi128));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_shuffle_ps(v256 a, v256 b, int imm8) => new v256(Sse.shuffle_ps(a.Lo128, b.Lo128, imm8), Sse.shuffle_ps(a.Hi128, b.Hi128, imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_shuffle_pd(v256 a, v256 b, int imm8) => new v256(Sse2.shuffle_pd(a.Lo128, b.Lo128, imm8 & 3), Sse2.shuffle_pd(a.Hi128, b.Hi128, (imm8 >> 2) & 3));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_unpacklo_ps(v256 a, v256 b) => new v256(Sse.unpacklo_ps(a.Lo128, b.Lo128), Sse.unpacklo_ps(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_unpackhi_ps(v256 a, v256 b) => new v256(Sse.unpackhi_ps(a.Lo128, b.Lo128), Sse.unpackhi_ps(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_unpacklo_pd(v256 a, v256 b) => new v256(Sse2.unpacklo_pd(a.Lo128, b.Lo128), Sse2.unpacklo_pd(a.Hi128, b.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_unpackhi_pd(v256 a, v256 b) => new v256(Sse2.unpackhi_pd(a.Lo128, b.Lo128), Sse2.unpackhi_pd(a.Hi128, b.Hi128));

            // Setters
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_set1_epi8(byte a) => new v256(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_set1_epi16(short a) => new v256(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_set1_epi32(int a) => new v256(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_set1_epi64x(long a) => new v256(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_set1_ps(float a) => new v256(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_set1_pd(double a) => new v256(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_setzero_ps() => default;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_setzero_pd() => default;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_setzero_si256() => default;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_undefined_ps() => default;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_undefined_pd() => default;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_undefined_si256() => default;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_set_epi8(byte e31_, byte e30_, byte e29_, byte e28_, byte e27_, byte e26_, byte e25_, byte e24_, byte e23_, byte e22_, byte e21_, byte e20_, byte e19_, byte e18_, byte e17_, byte e16_, byte e15_, byte e14_, byte e13_, byte e12_, byte e11_, byte e10_, byte e9_, byte e8_, byte e7_, byte e6_, byte e5_, byte e4_, byte e3_, byte e2_, byte e1_, byte e0_)
                => new v256(e0_, e1_, e2_, e3_, e4_, e5_, e6_, e7_, e8_, e9_, e10_, e11_, e12_, e13_, e14_, e15_, e16_, e17_, e18_, e19_, e20_, e21_, e22_, e23_, e24_, e25_, e26_, e27_, e28_, e29_, e30_, e31_);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_setr_epi8(byte e31_, byte e30_, byte e29_, byte e28_, byte e27_, byte e26_, byte e25_, byte e24_, byte e23_, byte e22_, byte e21_, byte e20_, byte e19_, byte e18_, byte e17_, byte e16_, byte e15_, byte e14_, byte e13_, byte e12_, byte e11_, byte e10_, byte e9_, byte e8_, byte e7_, byte e6_, byte e5_, byte e4_, byte e3_, byte e2_, byte e1_, byte e0_)
                => new v256(e31_, e30_, e29_, e28_, e27_, e26_, e25_, e24_, e23_, e22_, e21_, e20_, e19_, e18_, e17_, e16_, e15_, e14_, e13_, e12_, e11_, e10_, e9_, e8_, e7_, e6_, e5_, e4_, e3_, e2_, e1_, e0_);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_set_epi16(short e15_, short e14_, short e13_, short e12_, short e11_, short e10_, short e9_, short e8_, short e7_, short e6_, short e5_, short e4_, short e3_, short e2_, short e1_, short e0_)
                => new v256(e0_, e1_, e2_, e3_, e4_, e5_, e6_, e7_, e8_, e9_, e10_, e11_, e12_, e13_, e14_, e15_);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_setr_epi16(short e15_, short e14_, short e13_, short e12_, short e11_, short e10_, short e9_, short e8_, short e7_, short e6_, short e5_, short e4_, short e3_, short e2_, short e1_, short e0_)
                => new v256(e15_, e14_, e13_, e12_, e11_, e10_, e9_, e8_, e7_, e6_, e5_, e4_, e3_, e2_, e1_, e0_);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_set_epi32(int e7, int e6, int e5, int e4, int e3, int e2, int e1, int e0)
                => new v256(e0, e1, e2, e3, e4, e5, e6, e7);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_setr_epi32(int e7, int e6, int e5, int e4, int e3, int e2, int e1, int e0)
                => new v256(e7, e6, e5, e4, e3, e2, e1, e0);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_set_epi64x(long e3, long e2, long e1, long e0) => new v256(e0, e1, e2, e3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_setr_epi64x(long e3, long e2, long e1, long e0) => new v256(e3, e2, e1, e0);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_set_ps(float e7, float e6, float e5, float e4, float e3, float e2, float e1, float e0)
                => new v256(e0, e1, e2, e3, e4, e5, e6, e7);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_setr_ps(float e7, float e6, float e5, float e4, float e3, float e2, float e1, float e0)
                => new v256(e7, e6, e5, e4, e3, e2, e1, e0);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_set_pd(double d, double c, double b, double a) => new v256(a, b, c, d);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_setr_pd(double d, double c, double b, double a) => new v256(d, c, b, a);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_set_m128(v128 hi, v128 lo) => new v256(lo, hi);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_set_m128d(v128 hi, v128 lo) => new v256(lo, hi);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_set_m128i(v128 hi, v128 lo) => new v256(lo, hi);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_setr_m128(v128 hi, v128 lo) => new v256(hi, lo);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_setr_m128d(v128 hi, v128 lo) => new v256(hi, lo);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_setr_m128i(v128 hi, v128 lo) => new v256(hi, lo);

            // Tests & state control
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int mm256_testz_si256(v256 a, v256 b) => ((a.ULong0 & b.ULong0) == 0UL && (a.ULong1 & b.ULong1) == 0UL && (a.ULong2 & b.ULong2) == 0UL && (a.ULong3 & b.ULong3) == 0UL) ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int mm256_testc_si256(v256 a, v256 b) => ((~a.ULong0 & b.ULong0) == 0UL && (~a.ULong1 & b.ULong1) == 0UL && (~a.ULong2 & b.ULong2) == 0UL && (~a.ULong3 & b.ULong3) == 0UL) ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int mm256_testnzc_si256(v256 a, v256 b) => (mm256_testz_si256(a, b) == 0 && mm256_testc_si256(a, b) == 0) ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int mm256_testz_ps(v256 a, v256 b) => ((mm256_movemask_ps(a) & mm256_movemask_ps(b)) == 0) ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int mm256_testc_ps(v256 a, v256 b) => (((~mm256_movemask_ps(a)) & mm256_movemask_ps(b)) == 0) ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int mm256_testnzc_ps(v256 a, v256 b) => (mm256_testz_ps(a, b) == 0 && mm256_testc_ps(a, b) == 0) ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int mm256_testz_pd(v256 a, v256 b) => ((mm256_movemask_pd(a) & mm256_movemask_pd(b)) == 0) ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int mm256_testc_pd(v256 a, v256 b) => (((~mm256_movemask_pd(a)) & mm256_movemask_pd(b)) == 0) ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int mm256_testnzc_pd(v256 a, v256 b) => (mm256_testz_pd(a, b) == 0 && mm256_testc_pd(a, b) == 0) ? 1 : 0;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void mm256_zeroall() { }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void mm256_zeroupper() { }
        }
    }
}
