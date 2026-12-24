// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Runtime.CompilerServices;

namespace Unity.Burst.Intrinsics
{
    public static unsafe partial class X86
    {
        public static class Fma
        {
            public static bool IsFmaSupported => false;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private static float FmaF32(float a, float b, float c) => (float)((double)a * (double)b + (double)c);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fmadd_ps(v128 a, v128 b, v128 c)
                => new v128(FmaF32(a.Float0, b.Float0, c.Float0), FmaF32(a.Float1, b.Float1, c.Float1), FmaF32(a.Float2, b.Float2, c.Float2), FmaF32(a.Float3, b.Float3, c.Float3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fmadd_pd(v128 a, v128 b, v128 c)
                => new v128(a.Double0 * b.Double0 + c.Double0, a.Double1 * b.Double1 + c.Double1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fmadd_ss(v128 a, v128 b, v128 c) { a.Float0 = FmaF32(a.Float0, b.Float0, c.Float0); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fmadd_sd(v128 a, v128 b, v128 c) { a.Double0 = a.Double0 * b.Double0 + c.Double0; return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fmaddsub_ps(v128 a, v128 b, v128 c)
                => new v128(FmaF32(a.Float0, b.Float0, -c.Float0), FmaF32(a.Float1, b.Float1, c.Float1), FmaF32(a.Float2, b.Float2, -c.Float2), FmaF32(a.Float3, b.Float3, c.Float3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fmaddsub_pd(v128 a, v128 b, v128 c)
                => new v128(a.Double0 * b.Double0 - c.Double0, a.Double1 * b.Double1 + c.Double1);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fmsub_ps(v128 a, v128 b, v128 c)
                => new v128(FmaF32(a.Float0, b.Float0, -c.Float0), FmaF32(a.Float1, b.Float1, -c.Float1), FmaF32(a.Float2, b.Float2, -c.Float2), FmaF32(a.Float3, b.Float3, -c.Float3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fmsub_pd(v128 a, v128 b, v128 c)
                => new v128(a.Double0 * b.Double0 - c.Double0, a.Double1 * b.Double1 - c.Double1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fmsub_ss(v128 a, v128 b, v128 c) { a.Float0 = FmaF32(a.Float0, b.Float0, -c.Float0); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fmsub_sd(v128 a, v128 b, v128 c) { a.Double0 = a.Double0 * b.Double0 - c.Double0; return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fmsubadd_ps(v128 a, v128 b, v128 c)
                => new v128(FmaF32(a.Float0, b.Float0, c.Float0), FmaF32(a.Float1, b.Float1, -c.Float1), FmaF32(a.Float2, b.Float2, c.Float2), FmaF32(a.Float3, b.Float3, -c.Float3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fmsubadd_pd(v128 a, v128 b, v128 c)
                => new v128(a.Double0 * b.Double0 + c.Double0, a.Double1 * b.Double1 - c.Double1);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fnmadd_ps(v128 a, v128 b, v128 c)
                => new v128(FmaF32(-a.Float0, b.Float0, c.Float0), FmaF32(-a.Float1, b.Float1, c.Float1), FmaF32(-a.Float2, b.Float2, c.Float2), FmaF32(-a.Float3, b.Float3, c.Float3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fnmadd_pd(v128 a, v128 b, v128 c)
                => new v128(-(a.Double0 * b.Double0) + c.Double0, -(a.Double1 * b.Double1) + c.Double1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fnmadd_ss(v128 a, v128 b, v128 c) { a.Float0 = FmaF32(-a.Float0, b.Float0, c.Float0); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fnmadd_sd(v128 a, v128 b, v128 c) { a.Double0 = -(a.Double0 * b.Double0) + c.Double0; return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fnmsub_ps(v128 a, v128 b, v128 c)
                => new v128(FmaF32(-a.Float0, b.Float0, -c.Float0), FmaF32(-a.Float1, b.Float1, -c.Float1), FmaF32(-a.Float2, b.Float2, -c.Float2), FmaF32(-a.Float3, b.Float3, -c.Float3));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fnmsub_pd(v128 a, v128 b, v128 c)
                => new v128(-(a.Double0 * b.Double0) - c.Double0, -(a.Double1 * b.Double1) - c.Double1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fnmsub_ss(v128 a, v128 b, v128 c) { a.Float0 = FmaF32(-a.Float0, b.Float0, -c.Float0); return a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 fnmsub_sd(v128 a, v128 b, v128 c) { a.Double0 = -(a.Double0 * b.Double0) - c.Double0; return a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_fmadd_ps(v256 a, v256 b, v256 c) => new v256(fmadd_ps(a.Lo128, b.Lo128, c.Lo128), fmadd_ps(a.Hi128, b.Hi128, c.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_fmadd_pd(v256 a, v256 b, v256 c) => new v256(fmadd_pd(a.Lo128, b.Lo128, c.Lo128), fmadd_pd(a.Hi128, b.Hi128, c.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_fmaddsub_ps(v256 a, v256 b, v256 c) => new v256(fmaddsub_ps(a.Lo128, b.Lo128, c.Lo128), fmaddsub_ps(a.Hi128, b.Hi128, c.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_fmaddsub_pd(v256 a, v256 b, v256 c) => new v256(fmaddsub_pd(a.Lo128, b.Lo128, c.Lo128), fmaddsub_pd(a.Hi128, b.Hi128, c.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_fmsub_ps(v256 a, v256 b, v256 c) => new v256(fmsub_ps(a.Lo128, b.Lo128, c.Lo128), fmsub_ps(a.Hi128, b.Hi128, c.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_fmsub_pd(v256 a, v256 b, v256 c) => new v256(fmsub_pd(a.Lo128, b.Lo128, c.Lo128), fmsub_pd(a.Hi128, b.Hi128, c.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_fmsubadd_ps(v256 a, v256 b, v256 c) => new v256(fmsubadd_ps(a.Lo128, b.Lo128, c.Lo128), fmsubadd_ps(a.Hi128, b.Hi128, c.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_fmsubadd_pd(v256 a, v256 b, v256 c) => new v256(fmsubadd_pd(a.Lo128, b.Lo128, c.Lo128), fmsubadd_pd(a.Hi128, b.Hi128, c.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_fnmadd_ps(v256 a, v256 b, v256 c) => new v256(fnmadd_ps(a.Lo128, b.Lo128, c.Lo128), fnmadd_ps(a.Hi128, b.Hi128, c.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_fnmadd_pd(v256 a, v256 b, v256 c) => new v256(fnmadd_pd(a.Lo128, b.Lo128, c.Lo128), fnmadd_pd(a.Hi128, b.Hi128, c.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_fnmsub_ps(v256 a, v256 b, v256 c) => new v256(fnmsub_ps(a.Lo128, b.Lo128, c.Lo128), fnmsub_ps(a.Hi128, b.Hi128, c.Hi128));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v256 mm256_fnmsub_pd(v256 a, v256 b, v256 c) => new v256(fnmsub_pd(a.Lo128, b.Lo128, c.Lo128), fnmsub_pd(a.Hi128, b.Hi128, c.Hi128));
        }
    }
}
