// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System.Runtime.CompilerServices;

namespace Unity.Mathematics
{
    public static partial class noise
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float3 SimplexRotating2D(float2 pos, float2 per, float rot, bool periodic)
        {
            // Sheared equilateral simplex grid with vertical cell height 1.0
            // Opposite-edge altitude squared is 1 / 1.25 = 0.8 (exact C2 radial support)
            float2 uv = new float2(pos.x + pos.y * 0.5f, pos.y);
            float2 i0 = math.floor(uv);
            float2 f0 = uv - i0;

            float2 i1 = f0.x > f0.y ? new float2(1.0f, 0.0f) : new float2(0.0f, 1.0f);
            float2 p0 = i0;
            float2 p1 = i0 + i1;
            float2 p2 = i0 + 1.0f;

            // Offsets from sample point to the 3 simplex vertices in (x, y) space
            float2 d0 = new float2(f0.x - 0.5f * f0.y, f0.y);
            float2 d1 = d0 - new float2(i1.x - 0.5f * i1.y, i1.y);
            float2 d2 = d0 - new float2(0.5f, 1.0f);

            float3 px = new float3(p0.x, p1.x, p2.x);
            float3 py = new float3(p0.y, p1.y, p2.y);

            if (periodic)
            {
                if (per.y > 0.0f)
                {
                    float3 qy = math.floor(py / per.y);
                    py -= qy * per.y;
                    px -= 0.5f * qy * per.y;
                }
                if (per.x > 0.0f)
                {
                    px -= math.floor(px / per.x) * per.x;
                }
            }

            float3 perm = permute(permute(mod289(py)) + mod289(px));

            // Gradient angle in radians; rot is measured in full turns (period 1.0)
            float3 theta = perm * (math.TAU / 41.0f) + rot * math.TAU;
            math.sincos(theta, out float3 gy, out float3 gx);

            float2 g0 = new float2(gx.x, gy.x);
            float2 g1 = new float2(gx.y, gy.y);
            float2 g2 = new float2(gx.z, gy.z);

            float3 w = math.max(0.8f - new float3(math.dot(d0, d0), math.dot(d1, d1), math.dot(d2, d2)), 0.0f);
            float3 w2 = w * w;
            float3 w3 = w2 * w;
            float3 w4 = w2 * w2;

            float3 gd = new float3(math.dot(g0, d0), math.dot(g1, d1), math.dot(g2, d2));

            const float scale = 10.9f;
            float value = scale * math.dot(w4, gd);

            float3 dw = -8.0f * w3 * gd;
            float2 grad = scale * (
                w4.x * g0 + w4.y * g1 + w4.z * g2 +
                dw.x * d0 + dw.y * d1 + dw.z * d2);

            return new float3(value, grad.x, grad.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float srnoise(float2 pos, float rot) => SimplexRotating2D(pos, float2.zero, rot, false).x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float srnoise(float2 pos) => SimplexRotating2D(pos, float2.zero, 0.0f, false).x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 srdnoise(float2 pos, float rot) => SimplexRotating2D(pos, float2.zero, rot, false);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 srdnoise(float2 pos) => SimplexRotating2D(pos, float2.zero, 0.0f, false);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float psrnoise(float2 pos, float2 per, float rot) => SimplexRotating2D(pos, per, rot, true).x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float psrnoise(float2 pos, float2 per) => SimplexRotating2D(pos, per, 0.0f, true).x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 psrdnoise(float2 pos, float2 per, float rot) => SimplexRotating2D(pos, per, rot, true);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 psrdnoise(float2 pos, float2 per) => SimplexRotating2D(pos, per, 0.0f, true);
    }
}
