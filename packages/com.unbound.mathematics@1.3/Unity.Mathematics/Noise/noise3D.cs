// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System;
using System.Runtime.CompilerServices;

namespace Unity.Mathematics
{
    public static partial class noise
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float SNoise3Corner(float p, float dx, float dy, float dz, float m)
        {
            const float n_ = 1.0f / 7.0f;
            m *= m;
            m *= m;
            float j = p - 49.0f * MathF.Floor(p * (1.0f / 49.0f));
            float x_ = MathF.Floor(j * n_);
            float y_ = MathF.Floor(j - 7.0f * x_);
            float gx = x_ * (2.0f * n_) + (0.5f * n_ - 1.0f);
            float gy = y_ * (2.0f * n_) + (0.5f * n_ - 1.0f);
            float gz = 1.0f - MathF.Abs(gx) - MathF.Abs(gy);
            if (gz <= 0.0f)
            {
                gx -= MathF.Floor(gx) * 2.0f + 1.0f;
                gy -= MathF.Floor(gy) * 2.0f + 1.0f;
            }
            float norm = 1.79284291400159f - 0.85373472095314f * (gx * gx + gy * gy + gz * gz);
            return m * norm * (gx * dx + gy * dy + gz * dz);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float snoise(float3 v)
        {
            const float C_x = 1.0f / 6.0f;
            const float C_y = 1.0f / 3.0f;

            float s = (v.x + v.y + v.z) * C_y;
            float ix = MathF.Floor(v.x + s);
            float iy = MathF.Floor(v.y + s);
            float iz = MathF.Floor(v.z + s);
            float t = (ix + iy + iz) * C_x;
            float x0x = v.x - ix + t;
            float x0y = v.y - iy + t;
            float x0z = v.z - iz + t;

            float gx = x0x >= x0y ? 1.0f : 0.0f;
            float gy = x0y >= x0z ? 1.0f : 0.0f;
            float gz = x0z >= x0x ? 1.0f : 0.0f;
            float lx = 1.0f - gx;
            float ly = 1.0f - gy;
            float lz = 1.0f - gz;

            float i1x = gx < lz ? gx : lz;
            float i1y = gy < lx ? gy : lx;
            float i1z = gz < ly ? gz : ly;
            float i2x = gx > lz ? gx : lz;
            float i2y = gy > lx ? gy : lx;
            float i2z = gz > ly ? gz : ly;

            float x1x = x0x - i1x + C_x;
            float x1y = x0y - i1y + C_x;
            float x1z = x0z - i1z + C_x;
            float x2x = x0x - i2x + C_y;
            float x2y = x0y - i2y + C_y;
            float x2z = x0z - i2z + C_y;
            float x3x = x0x - 0.5f;
            float x3y = x0y - 0.5f;
            float x3z = x0z - 0.5f;

            ix -= MathF.Floor(ix * (1.0f / 289.0f)) * 289.0f;
            iy -= MathF.Floor(iy * (1.0f / 289.0f)) * 289.0f;
            iz -= MathF.Floor(iz * (1.0f / 289.0f)) * 289.0f;

            float sum = 0.0f;
            float m0 = 0.6f - (x0x * x0x + x0y * x0y + x0z * x0z);
            if (m0 > 0.0f)
            {
                float p0 = PermuteScalar(PermuteScalar(PermuteScalar(iz) + iy) + ix);
                sum += SNoise3Corner(p0, x0x, x0y, x0z, m0);
            }
            float m1 = 0.6f - (x1x * x1x + x1y * x1y + x1z * x1z);
            if (m1 > 0.0f)
            {
                float p1 = PermuteScalar(PermuteScalar(PermuteScalar(iz + i1z) + iy + i1y) + ix + i1x);
                sum += SNoise3Corner(p1, x1x, x1y, x1z, m1);
            }
            float m2 = 0.6f - (x2x * x2x + x2y * x2y + x2z * x2z);
            if (m2 > 0.0f)
            {
                float p2 = PermuteScalar(PermuteScalar(PermuteScalar(iz + i2z) + iy + i2y) + ix + i2x);
                sum += SNoise3Corner(p2, x2x, x2y, x2z, m2);
            }
            float m3 = 0.6f - (x3x * x3x + x3y * x3y + x3z * x3z);
            if (m3 > 0.0f)
            {
                float p3 = PermuteScalar(PermuteScalar(PermuteScalar(iz + 1.0f) + iy + 1.0f) + ix + 1.0f);
                sum += SNoise3Corner(p3, x3x, x3y, x3z, m3);
            }
            return 42.0f * sum;
        }
    }
}
