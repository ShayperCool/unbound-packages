// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System.Runtime.CompilerServices;

namespace Unity.Mathematics
{
    public static partial class noise
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 cellular(float2 P)
        {
            const float K = 0.142857142857f; // 1/7
            const float Ko = 0.428571428571f; // 3/7
            const float jitter = 1.0f;

            float2 Pi = mod289(math.floor(P));
            float2 Pf = math.frac(P);
            float3 oi = new float3(-1.0f, 0.0f, 1.0f);
            float3 of = new float3(-0.5f, 0.5f, 1.5f);

            float3 px = permute(Pi.x + oi);
            float3 p = permute(px.x + Pi.y + oi);
            float3 ox = math.frac(p * K) - Ko;
            float3 oy = mod7(math.floor(p * K)) * K - Ko;
            float3 dx = Pf.x + 0.5f + jitter * ox;
            float3 dy = Pf.y - of + jitter * oy;
            float3 d1 = dx * dx + dy * dy;

            p = permute(px.y + Pi.y + oi);
            ox = math.frac(p * K) - Ko;
            oy = mod7(math.floor(p * K)) * K - Ko;
            dx = Pf.x - 0.5f + jitter * ox;
            dy = Pf.y - of + jitter * oy;
            float3 d2 = dx * dx + dy * dy;

            p = permute(px.z + Pi.y + oi);
            ox = math.frac(p * K) - Ko;
            oy = mod7(math.floor(p * K)) * K - Ko;
            dx = Pf.x - 1.5f + jitter * ox;
            dy = Pf.y - of + jitter * oy;
            float3 d3 = dx * dx + dy * dy;

            float3 d1a = math.min(d1, d2);
            d2 = math.max(d1, d2);
            d2 = math.min(d2, d3);
            d1 = math.min(d1a, d2);
            d2 = math.max(d1a, d2);
            d1.xy = d1.x < d1.y ? d1.xy : d1.yx;
            d1.xz = d1.x < d1.z ? d1.xz : d1.zx;
            d1.yz = math.min(d1.yz, d2.yz);
            d1.y = math.min(d1.y, d1.z);
            d1.y = math.min(d1.y, d2.x);
            return math.sqrt(d1.xy);
        }
    }
}
