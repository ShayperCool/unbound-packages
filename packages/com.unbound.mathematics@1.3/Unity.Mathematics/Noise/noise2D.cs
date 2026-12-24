// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System;
using System.Runtime.CompilerServices;

namespace Unity.Mathematics
{
    public static partial class noise
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float PermuteScalar(float x)
        {
            float t = (34.0f * x + 1.0f) * x;
            return t - MathF.Floor(t * (1.0f / 289.0f)) * 289.0f;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float snoise(float2 v)
        {
            const float C_x = 0.211324865405187f;
            const float C_y = 0.366025403784439f;
            const float C_z = -0.577350269189626f;
            const float C_w = 0.024390243902439f;

            float s = (v.x + v.y) * C_y;
            float ix = MathF.Floor(v.x + s);
            float iy = MathF.Floor(v.y + s);
            float t = (ix + iy) * C_x;
            float x0x = v.x - ix + t;
            float x0y = v.y - iy + t;

            float i1x, i1y;
            if (x0x > x0y) { i1x = 1.0f; i1y = 0.0f; }
            else { i1x = 0.0f; i1y = 1.0f; }

            float x1x = x0x + C_x - i1x;
            float x1y = x0y + C_x - i1y;
            float x2x = x0x + C_z;
            float x2y = x0y + C_z;

            ix -= MathF.Floor(ix * (1.0f / 289.0f)) * 289.0f;
            iy -= MathF.Floor(iy * (1.0f / 289.0f)) * 289.0f;

            float p0 = PermuteScalar(PermuteScalar(iy) + ix);
            float p1 = PermuteScalar(PermuteScalar(iy + i1y) + ix + i1x);
            float p2 = PermuteScalar(PermuteScalar(iy + 1.0f) + ix + 1.0f);

            float m0 = 0.5f - (x0x * x0x + x0y * x0y);
            float m1 = 0.5f - (x1x * x1x + x1y * x1y);
            float m2 = 0.5f - (x2x * x2x + x2y * x2y);

            float sum = 0.0f;
            if (m0 > 0.0f)
            {
                m0 *= m0; m0 *= m0;
                float f = p0 * C_w;
                float x = 2.0f * (f - MathF.Floor(f)) - 1.0f;
                float h = MathF.Abs(x) - 0.5f;
                float a0 = x - MathF.Floor(x + 0.5f);
                m0 *= 1.79284291400159f - 0.85373472095314f * (a0 * a0 + h * h);
                sum += m0 * (a0 * x0x + h * x0y);
            }
            if (m1 > 0.0f)
            {
                m1 *= m1; m1 *= m1;
                float f = p1 * C_w;
                float x = 2.0f * (f - MathF.Floor(f)) - 1.0f;
                float h = MathF.Abs(x) - 0.5f;
                float a0 = x - MathF.Floor(x + 0.5f);
                m1 *= 1.79284291400159f - 0.85373472095314f * (a0 * a0 + h * h);
                sum += m1 * (a0 * x1x + h * x1y);
            }
            if (m2 > 0.0f)
            {
                m2 *= m2; m2 *= m2;
                float f = p2 * C_w;
                float x = 2.0f * (f - MathF.Floor(f)) - 1.0f;
                float h = MathF.Abs(x) - 0.5f;
                float a0 = x - MathF.Floor(x + 0.5f);
                m2 *= 1.79284291400159f - 0.85373472095314f * (a0 * a0 + h * h);
                sum += m2 * (a0 * x2x + h * x2y);
            }
            return 130.0f * sum;
        }
    }
}
