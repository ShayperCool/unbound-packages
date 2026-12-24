// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.CompilerServices;

namespace Unity.Burst.Intrinsics
{
    public static unsafe partial class X86
    {
        public static class Sse
        {
            public static bool IsSseSupported => false;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int SHUFFLE(int d, int c, int b, int a)
            {
                return ((d & 3) << 6) | ((c & 3) << 4) | ((b & 3) << 2) | (a & 3);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void TRANSPOSE4_PS(ref v128 row0, ref v128 row1, ref v128 row2, ref v128 row3)
            {
                v128 tmp0 = unpacklo_ps(row0, row1);
                v128 tmp2 = unpacklo_ps(row2, row3);
                v128 tmp1 = unpackhi_ps(row0, row1);
                v128 tmp3 = unpackhi_ps(row2, row3);
                row0 = movelh_ps(tmp0, tmp2);
                row1 = movehl_ps(tmp2, tmp0);
                row2 = movelh_ps(tmp1, tmp3);
                row3 = movehl_ps(tmp3, tmp1);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 add_ps(v128 a, v128 b)
            {
                return new v128(a.Float0 + b.Float0, a.Float1 + b.Float1, a.Float2 + b.Float2, a.Float3 + b.Float3);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 add_ss(v128 a, v128 b)
            {
                a.Float0 += b.Float0;
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sub_ps(v128 a, v128 b)
            {
                return new v128(a.Float0 - b.Float0, a.Float1 - b.Float1, a.Float2 - b.Float2, a.Float3 - b.Float3);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sub_ss(v128 a, v128 b)
            {
                a.Float0 -= b.Float0;
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mul_ps(v128 a, v128 b)
            {
                return new v128(a.Float0 * b.Float0, a.Float1 * b.Float1, a.Float2 * b.Float2, a.Float3 * b.Float3);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mul_ss(v128 a, v128 b)
            {
                a.Float0 *= b.Float0;
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 div_ps(v128 a, v128 b)
            {
                return new v128(a.Float0 / b.Float0, a.Float1 / b.Float1, a.Float2 / b.Float2, a.Float3 / b.Float3);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 div_ss(v128 a, v128 b)
            {
                a.Float0 /= b.Float0;
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sqrt_ps(v128 a)
            {
                return new v128(MathF.Sqrt(a.Float0), MathF.Sqrt(a.Float1), MathF.Sqrt(a.Float2), MathF.Sqrt(a.Float3));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sqrt_ss(v128 a)
            {
                a.Float0 = MathF.Sqrt(a.Float0);
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 rcp_ps(v128 a)
            {
                return new v128(1.0f / a.Float0, 1.0f / a.Float1, 1.0f / a.Float2, 1.0f / a.Float3);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 rcp_ss(v128 a)
            {
                a.Float0 = 1.0f / a.Float0;
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 rsqrt_ps(v128 a)
            {
                return new v128(1.0f / MathF.Sqrt(a.Float0), 1.0f / MathF.Sqrt(a.Float1), 1.0f / MathF.Sqrt(a.Float2), 1.0f / MathF.Sqrt(a.Float3));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 rsqrt_ss(v128 a)
            {
                a.Float0 = 1.0f / MathF.Sqrt(a.Float0);
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 min_ps(v128 a, v128 b)
            {
                return new v128(
                    a.Float0 < b.Float0 ? a.Float0 : b.Float0,
                    a.Float1 < b.Float1 ? a.Float1 : b.Float1,
                    a.Float2 < b.Float2 ? a.Float2 : b.Float2,
                    a.Float3 < b.Float3 ? a.Float3 : b.Float3);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 min_ss(v128 a, v128 b)
            {
                a.Float0 = a.Float0 < b.Float0 ? a.Float0 : b.Float0;
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 max_ps(v128 a, v128 b)
            {
                return new v128(
                    a.Float0 > b.Float0 ? a.Float0 : b.Float0,
                    a.Float1 > b.Float1 ? a.Float1 : b.Float1,
                    a.Float2 > b.Float2 ? a.Float2 : b.Float2,
                    a.Float3 > b.Float3 ? a.Float3 : b.Float3);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 max_ss(v128 a, v128 b)
            {
                a.Float0 = a.Float0 > b.Float0 ? a.Float0 : b.Float0;
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 and_ps(v128 a, v128 b) => new v128(a.ULong0 & b.ULong0, a.ULong1 & b.ULong1);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 andnot_ps(v128 a, v128 b) => new v128(~a.ULong0 & b.ULong0, ~a.ULong1 & b.ULong1);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 or_ps(v128 a, v128 b) => new v128(a.ULong0 | b.ULong0, a.ULong1 | b.ULong1);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 xor_ps(v128 a, v128 b) => new v128(a.ULong0 ^ b.ULong0, a.ULong1 ^ b.ULong1);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private static uint Mask32(bool c) => c ? 0xFFFFFFFFu : 0u;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpeq_ps(v128 a, v128 b) => new v128(Mask32(a.Float0 == b.Float0), Mask32(a.Float1 == b.Float1), Mask32(a.Float2 == b.Float2), Mask32(a.Float3 == b.Float3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpeq_ss(v128 a, v128 b) { a.UInt0 = Mask32(a.Float0 == b.Float0); return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmplt_ps(v128 a, v128 b) => new v128(Mask32(a.Float0 < b.Float0), Mask32(a.Float1 < b.Float1), Mask32(a.Float2 < b.Float2), Mask32(a.Float3 < b.Float3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmplt_ss(v128 a, v128 b) { a.UInt0 = Mask32(a.Float0 < b.Float0); return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmple_ps(v128 a, v128 b) => new v128(Mask32(a.Float0 <= b.Float0), Mask32(a.Float1 <= b.Float1), Mask32(a.Float2 <= b.Float2), Mask32(a.Float3 <= b.Float3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmple_ss(v128 a, v128 b) { a.UInt0 = Mask32(a.Float0 <= b.Float0); return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpgt_ps(v128 a, v128 b) => new v128(Mask32(a.Float0 > b.Float0), Mask32(a.Float1 > b.Float1), Mask32(a.Float2 > b.Float2), Mask32(a.Float3 > b.Float3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpgt_ss(v128 a, v128 b) { a.UInt0 = Mask32(a.Float0 > b.Float0); return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpge_ps(v128 a, v128 b) => new v128(Mask32(a.Float0 >= b.Float0), Mask32(a.Float1 >= b.Float1), Mask32(a.Float2 >= b.Float2), Mask32(a.Float3 >= b.Float3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpge_ss(v128 a, v128 b) { a.UInt0 = Mask32(a.Float0 >= b.Float0); return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpneq_ps(v128 a, v128 b) => new v128(Mask32(a.Float0 != b.Float0), Mask32(a.Float1 != b.Float1), Mask32(a.Float2 != b.Float2), Mask32(a.Float3 != b.Float3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpneq_ss(v128 a, v128 b) { a.UInt0 = Mask32(a.Float0 != b.Float0); return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpnlt_ps(v128 a, v128 b) => new v128(Mask32(!(a.Float0 < b.Float0)), Mask32(!(a.Float1 < b.Float1)), Mask32(!(a.Float2 < b.Float2)), Mask32(!(a.Float3 < b.Float3)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpnlt_ss(v128 a, v128 b) { a.UInt0 = Mask32(!(a.Float0 < b.Float0)); return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpnle_ps(v128 a, v128 b) => new v128(Mask32(!(a.Float0 <= b.Float0)), Mask32(!(a.Float1 <= b.Float1)), Mask32(!(a.Float2 <= b.Float2)), Mask32(!(a.Float3 <= b.Float3)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpnle_ss(v128 a, v128 b) { a.UInt0 = Mask32(!(a.Float0 <= b.Float0)); return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpngt_ps(v128 a, v128 b) => new v128(Mask32(!(a.Float0 > b.Float0)), Mask32(!(a.Float1 > b.Float1)), Mask32(!(a.Float2 > b.Float2)), Mask32(!(a.Float3 > b.Float3)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpngt_ss(v128 a, v128 b) { a.UInt0 = Mask32(!(a.Float0 > b.Float0)); return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpnge_ps(v128 a, v128 b) => new v128(Mask32(!(a.Float0 >= b.Float0)), Mask32(!(a.Float1 >= b.Float1)), Mask32(!(a.Float2 >= b.Float2)), Mask32(!(a.Float3 >= b.Float3)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpnge_ss(v128 a, v128 b) { a.UInt0 = Mask32(!(a.Float0 >= b.Float0)); return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpord_ps(v128 a, v128 b) => new v128(Mask32(!float.IsNaN(a.Float0) && !float.IsNaN(b.Float0)), Mask32(!float.IsNaN(a.Float1) && !float.IsNaN(b.Float1)), Mask32(!float.IsNaN(a.Float2) && !float.IsNaN(b.Float2)), Mask32(!float.IsNaN(a.Float3) && !float.IsNaN(b.Float3)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpord_ss(v128 a, v128 b) { a.UInt0 = Mask32(!float.IsNaN(a.Float0) && !float.IsNaN(b.Float0)); return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpunord_ps(v128 a, v128 b) => new v128(Mask32(float.IsNaN(a.Float0) || float.IsNaN(b.Float0)), Mask32(float.IsNaN(a.Float1) || float.IsNaN(b.Float1)), Mask32(float.IsNaN(a.Float2) || float.IsNaN(b.Float2)), Mask32(float.IsNaN(a.Float3) || float.IsNaN(b.Float3)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpunord_ss(v128 a, v128 b) { a.UInt0 = Mask32(float.IsNaN(a.Float0) || float.IsNaN(b.Float0)); return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int comieq_ss(v128 a, v128 b) => a.Float0 == b.Float0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int comilt_ss(v128 a, v128 b) => a.Float0 < b.Float0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int comile_ss(v128 a, v128 b) => a.Float0 <= b.Float0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int comigt_ss(v128 a, v128 b) => a.Float0 > b.Float0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int comige_ss(v128 a, v128 b) => a.Float0 >= b.Float0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int comineq_ss(v128 a, v128 b) => a.Float0 != b.Float0 ? 1 : 0;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int ucomieq_ss(v128 a, v128 b) => a.Float0 == b.Float0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int ucomilt_ss(v128 a, v128 b) => a.Float0 < b.Float0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int ucomile_ss(v128 a, v128 b) => a.Float0 <= b.Float0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int ucomigt_ss(v128 a, v128 b) => a.Float0 > b.Float0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int ucomige_ss(v128 a, v128 b) => a.Float0 >= b.Float0 ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int ucomineq_ss(v128 a, v128 b) => a.Float0 != b.Float0 ? 1 : 0;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int cvt_ss2si(v128 a) => RoundToInt32(a.Float0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int cvtss_si32(v128 a) => RoundToInt32(a.Float0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static long cvtss_si64(v128 a) => RoundToInt64(a.Float0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int cvtt_ss2si(v128 a) => TruncToInt32(a.Float0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int cvttss_si32(v128 a) => TruncToInt32(a.Float0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static long cvttss_si64(v128 a) => TruncToInt64(a.Float0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static float cvtss_f32(v128 a) => a.Float0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtsi32_ss(v128 a, int b) { a.Float0 = b; return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cvtsi64_ss(v128 a, long b) { a.Float0 = b; return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 load_ps(void* ptr) => *(v128*)(ptr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 loadu_ps(void* ptr) => *(v128*)(ptr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 loadu_si16(void* mem_addr)
            {
                v128 dst = default;
                dst.UShort0 = *(ushort*)(mem_addr);
                return dst;
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 loadu_si64(void* mem_addr)
            {
                v128 dst = default;
                dst.ULong0 = *(ulong*)(mem_addr);
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void store_ps(void* ptr, v128 val) => *(v128*)ptr = val;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void storeu_ps(void* ptr, v128 val) => *(v128*)ptr = val;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void storeu_si16(void* mem_addr, v128 a) => *(ushort*)mem_addr = a.UShort0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void storeu_si64(void* mem_addr, v128 a) => *(ulong*)mem_addr = a.ULong0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void stream_ps(void* mem_addr, v128 a) => *(v128*)mem_addr = a;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 move_ss(v128 a, v128 b)
            {
                a.Float0 = b.Float0;
                return a;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 movehl_ps(v128 a, v128 b)
            {
                return new v128(b.Float2, b.Float3, a.Float2, a.Float3);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 movelh_ps(v128 a, v128 b)
            {
                return new v128(a.Float0, a.Float1, b.Float0, b.Float1);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int movemask_ps(v128 a)
            {
                return (int)(((a.UInt0 >> 31) & 1u)
                    | (((a.UInt1 >> 31) & 1u) << 1)
                    | (((a.UInt2 >> 31) & 1u) << 2)
                    | (((a.UInt3 >> 31) & 1u) << 3));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 set1_ps(float a) => new v128(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 set_ps1(float a) => new v128(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 set_ps(float e3, float e2, float e1, float e0) => new v128(e0, e1, e2, e3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 setr_ps(float e3, float e2, float e1, float e0) => new v128(e3, e2, e1, e0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 set_ss(float a) => new v128(a, 0f, 0f, 0f);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 setzero_ps() => default;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 shuffle_ps(v128 a, v128 b, int imm8)
            {
                float* pa = &a.Float0;
                float* pb = &b.Float0;
                return new v128(
                    pa[imm8 & 3],
                    pa[(imm8 >> 2) & 3],
                    pb[(imm8 >> 4) & 3],
                    pb[(imm8 >> 6) & 3]);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 unpacklo_ps(v128 a, v128 b) => new v128(a.Float0, b.Float0, a.Float1, b.Float1);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 unpackhi_ps(v128 a, v128 b) => new v128(a.Float2, b.Float2, a.Float3, b.Float3);
        }
    }
}
