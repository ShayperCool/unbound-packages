// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Runtime.CompilerServices;

namespace Unity.Burst.Intrinsics
{
    public static unsafe partial class X86
    {
        public static class Bmi1
        {
            public static bool IsBmi1Supported => false;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static uint andn_u32(uint a, uint b) => ~a & b;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static ulong andn_u64(ulong a, ulong b) => ~a & b;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static uint bextr_u32(uint a, uint start, uint len)
            {
                uint s = start & 0xFFu;
                uint l = len & 0xFFu;
                if (s >= 32u || l == 0u) return 0u;
                uint shifted = a >> (int)s;
                return l >= 32u ? shifted : shifted & ((1u << (int)l) - 1u);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static ulong bextr_u64(ulong a, uint start, uint len)
            {
                uint s = start & 0xFFu;
                uint l = len & 0xFFu;
                if (s >= 64u || l == 0u) return 0UL;
                ulong shifted = a >> (int)s;
                return l >= 64u ? shifted : shifted & ((1UL << (int)l) - 1UL);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static uint bextr2_u32(uint a, uint control)
            {
                return bextr_u32(a, control & 0xFFu, (control >> 8) & 0xFFu);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static ulong bextr2_u64(ulong a, ulong control)
            {
                return bextr_u64(a, (uint)(control & 0xFFUL), (uint)((control >> 8) & 0xFFUL));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static uint blsi_u32(uint a) => a & unchecked(0u - a);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static ulong blsi_u64(ulong a) => a & unchecked(0UL - a);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static uint blsmsk_u32(uint a) => a ^ unchecked(a - 1u);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static ulong blsmsk_u64(ulong a) => a ^ unchecked(a - 1UL);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static uint blsr_u32(uint a) => a & unchecked(a - 1u);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static ulong blsr_u64(ulong a) => a & unchecked(a - 1UL);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static uint tzcnt_u32(uint a)
            {
                if (a == 0u) return 32u;
                uint n = 0u;
                if ((a & 0x0000FFFFu) == 0u) { n += 16u; a >>= 16; }
                if ((a & 0x000000FFu) == 0u) { n += 8u; a >>= 8; }
                if ((a & 0x0000000Fu) == 0u) { n += 4u; a >>= 4; }
                if ((a & 0x00000003u) == 0u) { n += 2u; a >>= 2; }
                if ((a & 0x00000001u) == 0u) { n += 1u; }
                return n;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static ulong tzcnt_u64(ulong a)
            {
                if (a == 0UL) return 64UL;
                uint lo = (uint)a;
                return lo != 0u ? tzcnt_u32(lo) : 32UL + tzcnt_u32((uint)(a >> 32));
            }
        }
    }
}
