// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Runtime.CompilerServices;

namespace Unity.Burst.Intrinsics
{
    public static unsafe partial class X86
    {
        public static class Sse3
        {
            public static bool IsSse3Supported => false;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 addsub_pd(v128 a, v128 b)
            {
                return new v128(a.Double0 - b.Double0, a.Double1 + b.Double1);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 addsub_ps(v128 a, v128 b)
            {
                return new v128(
                    a.Float0 - b.Float0,
                    a.Float1 + b.Float1,
                    a.Float2 - b.Float2,
                    a.Float3 + b.Float3);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 hadd_pd(v128 a, v128 b)
            {
                return new v128(a.Double0 + a.Double1, b.Double0 + b.Double1);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 hadd_ps(v128 a, v128 b)
            {
                return new v128(
                    a.Float0 + a.Float1,
                    a.Float2 + a.Float3,
                    b.Float0 + b.Float1,
                    b.Float2 + b.Float3);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 hsub_pd(v128 a, v128 b)
            {
                return new v128(a.Double0 - a.Double1, b.Double0 - b.Double1);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 hsub_ps(v128 a, v128 b)
            {
                return new v128(
                    a.Float0 - a.Float1,
                    a.Float2 - a.Float3,
                    b.Float0 - b.Float1,
                    b.Float2 - b.Float3);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 movedup_pd(v128 a)
            {
                return new v128(a.Double0, a.Double0);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 movehdup_ps(v128 a)
            {
                return new v128(a.Float1, a.Float1, a.Float3, a.Float3);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 moveldup_ps(v128 a)
            {
                return new v128(a.Float0, a.Float0, a.Float2, a.Float2);
            }
        }
    }
}
