// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Runtime.CompilerServices;

namespace Unity.Burst.Intrinsics
{
    public static unsafe partial class X86
    {
        public static class Bmi2
        {
            public static bool IsBmi2Supported => false;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static uint bzhi_u32(uint a, uint index)
            {
                uint n = index & 0xFFu;
                return n >= 32u ? a : a & ((1u << (int)n) - 1u);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static ulong bzhi_u64(ulong a, ulong index)
            {
                uint n = (uint)(index & 0xFFUL);
                return n >= 64u ? a : a & ((1UL << (int)n) - 1UL);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static uint mulx_u32(uint a, uint b, out uint hi)
            {
                ulong prod = (ulong)a * b;
                hi = (uint)(prod >> 32);
                return (uint)prod;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static ulong mulx_u64(ulong a, ulong b, out ulong hi)
            {
                return Intrinsics.Common.umul128(a, b, out hi);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static uint pdep_u32(uint a, uint mask)
            {
                uint res = 0u;
                uint srcBit = 1u;
                for (uint m = mask; m != 0u; m &= m - 1u)
                {
                    if ((a & srcBit) != 0u)
                    {
                        res |= m & unchecked(0u - m);
                    }
                    srcBit <<= 1;
                }
                return res;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static ulong pdep_u64(ulong a, ulong mask)
            {
                ulong res = 0UL;
                ulong srcBit = 1UL;
                for (ulong m = mask; m != 0UL; m &= m - 1UL)
                {
                    if ((a & srcBit) != 0UL)
                    {
                        res |= m & unchecked(0UL - m);
                    }
                    srcBit <<= 1;
                }
                return res;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static uint pext_u32(uint a, uint mask)
            {
                uint res = 0u;
                uint dstBit = 1u;
                for (uint m = mask; m != 0u; m &= m - 1u)
                {
                    if ((a & (m & unchecked(0u - m))) != 0u)
                    {
                        res |= dstBit;
                    }
                    dstBit <<= 1;
                }
                return res;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static ulong pext_u64(ulong a, ulong mask)
            {
                ulong res = 0UL;
                ulong dstBit = 1UL;
                for (ulong m = mask; m != 0UL; m &= m - 1UL)
                {
                    if ((a & (m & unchecked(0UL - m))) != 0UL)
                    {
                        res |= dstBit;
                    }
                    dstBit <<= 1;
                }
                return res;
            }
        }
    }
}
