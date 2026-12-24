// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Runtime.CompilerServices;

namespace Unity.Burst.Intrinsics
{
    public static unsafe partial class X86
    {
        public static class Popcnt
        {
            public static bool IsPopcntSupported => false;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int popcnt_u32(uint v)
            {
                v -= (v >> 1) & 0x55555555u;
                v = (v & 0x33333333u) + ((v >> 2) & 0x33333333u);
                return (int)(((v + (v >> 4)) & 0x0F0F0F0Fu) * 0x01010101u >> 24);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int popcnt_u64(ulong v)
            {
                v -= (v >> 1) & 0x5555555555555555UL;
                v = (v & 0x3333333333333333UL) + ((v >> 2) & 0x3333333333333333UL);
                return (int)(((v + (v >> 4)) & 0x0F0F0F0F0F0F0F0FUL) * 0x0101010101010101UL >> 56);
            }
        }
    }
}
