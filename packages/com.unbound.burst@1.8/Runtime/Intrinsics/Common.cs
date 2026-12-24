// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Runtime.CompilerServices;
using System.Threading;

namespace Unity.Burst.Intrinsics
{
    public static class Common
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Pause()
        {
            Thread.SpinWait(1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong umul128(ulong x, ulong y, out ulong high)
        {
            ulong x0 = (uint)x;
            ulong x1 = x >> 32;
            ulong y0 = (uint)y;
            ulong y1 = y >> 32;

            ulong p00 = x0 * y0;
            ulong p01 = x0 * y1;
            ulong p10 = x1 * y0;
            ulong p11 = x1 * y1;

            ulong middle = p10 + (p00 >> 32) + (uint)p01;
            high = p11 + (middle >> 32) + (p01 >> 32);
            return (middle << 32) | (uint)p00;
        }
    }
}
