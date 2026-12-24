// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System;
using System.Runtime.CompilerServices;

namespace Unity.Mathematics
{
    public static partial class noise
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 cellular2x2(float2 P)
        {
            const float K = 0.142857142857f;
            const float K2 = 0.0714285714285f;
            const float jitter = 0.8f;

            float fix = MathF.Floor(P.x);
            float fiy = MathF.Floor(P.y);
            float pfx = P.x - fix;
            float pfy = P.y - fiy;
            float pix = fix - MathF.Floor(fix * (1.0f / 289.0f)) * 289.0f;
            float piy = fiy - MathF.Floor(fiy * (1.0f / 289.0f)) * 289.0f;

            float px0 = PermuteScalar(pix);
            float px1 = PermuteScalar(pix + 1.0f);

            float p0 = PermuteScalar(px0 + piy);
            float p1 = PermuteScalar(px1 + piy);
            float p2 = PermuteScalar(px0 + piy + 1.0f);
            float p3 = PermuteScalar(px1 + piy + 1.0f);

            float ox0 = (p0 - MathF.Floor(p0 * K) * 7.0f) * K + K2;
            float t0 = MathF.Floor(p0 * K);
            float oy0 = (t0 - MathF.Floor(t0 * K) * 7.0f) * K + K2;
            float dx0 = pfx - 0.5f + jitter * ox0;
            float dy0 = pfy - 0.5f + jitter * oy0;
            float d0 = dx0 * dx0 + dy0 * dy0;

            float ox1 = (p1 - MathF.Floor(p1 * K) * 7.0f) * K + K2;
            float t1 = MathF.Floor(p1 * K);
            float oy1 = (t1 - MathF.Floor(t1 * K) * 7.0f) * K + K2;
            float dx1 = pfx - 1.5f + jitter * ox1;
            float dy1 = pfy - 0.5f + jitter * oy1;
            float d1 = dx1 * dx1 + dy1 * dy1;

            float ox2 = (p2 - MathF.Floor(p2 * K) * 7.0f) * K + K2;
            float t2 = MathF.Floor(p2 * K);
            float oy2 = (t2 - MathF.Floor(t2 * K) * 7.0f) * K + K2;
            float dx2 = pfx - 0.5f + jitter * ox2;
            float dy2 = pfy - 1.5f + jitter * oy2;
            float d2 = dx2 * dx2 + dy2 * dy2;

            float ox3 = (p3 - MathF.Floor(p3 * K) * 7.0f) * K + K2;
            float t3 = MathF.Floor(p3 * K);
            float oy3 = (t3 - MathF.Floor(t3 * K) * 7.0f) * K + K2;
            float dx3 = pfx - 1.5f + jitter * ox3;
            float dy3 = pfy - 1.5f + jitter * oy3;
            float d3 = dx3 * dx3 + dy3 * dy3;

            // Find two smallest distances without struct copies
            float min1 = d0;
            float min2 = d1;
            if (min2 < min1) { float tmp = min1; min1 = min2; min2 = tmp; }
            if (d2 < min1) { min2 = min1; min1 = d2; }
            else if (d2 < min2) { min2 = d2; }
            if (d3 < min1) { min2 = min1; min1 = d3; }
            else if (d3 < min2) { min2 = d3; }

            return new float2(MathF.Sqrt(min1), MathF.Sqrt(min2));
        }
    }
}
