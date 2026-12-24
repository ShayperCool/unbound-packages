// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System.Runtime.CompilerServices;

namespace Unity.Mathematics
{
    public static partial class noise
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 cellular2x2x2(float3 P)
        {
            const float K = 0.142857142857f;
            const float Ko = 0.428571428571f;
            const float K2 = 0.020408163265306f;
            const float Kz = 0.166666666667f;
            const float Kzo = 0.416666666667f;
            const float jitter = 0.8f;

            float3 Pi = mod289(math.floor(P));
            float3 Pf = math.frac(P);
            float4 Pfx = Pf.x + new float4(0.0f, -1.0f, 0.0f, -1.0f);
            float4 Pfy = Pf.y + new float4(0.0f, 0.0f, -1.0f, -1.0f);
            float4 p = permute(Pi.x + new float4(0.0f, 1.0f, 0.0f, 1.0f));
            p = permute(p + Pi.y + new float4(0.0f, 0.0f, 1.0f, 1.0f));
            float4 p1 = permute(p + Pi.z);
            float4 p2 = permute(p + Pi.z + 1.0f);

            float4 ox1 = math.frac(p1 * K) - Ko;
            float4 oy1 = mod7(math.floor(p1 * K)) * K - Ko;
            float4 oz1 = math.floor(p1 * K2) * Kz - Kzo;

            float4 ox2 = math.frac(p2 * K) - Ko;
            float4 oy2 = mod7(math.floor(p2 * K)) * K - Ko;
            float4 oz2 = math.floor(p2 * K2) * Kz - Kzo;

            float4 dx1 = Pfx + jitter * ox1;
            float4 dy1 = Pfy + jitter * oy1;
            float4 dz1 = Pf.z + jitter * oz1;

            float4 dx2 = Pfx + jitter * ox2;
            float4 dy2 = Pfy + jitter * oy2;
            float4 dz2 = Pf.z - 1.0f + jitter * oz2;

            float4 d1 = dx1 * dx1 + dy1 * dy1 + dz1 * dz1;
            float4 d2 = dx2 * dx2 + dy2 * dy2 + dz2 * dz2;

            float4 d = math.min(d1, d2);
            d2 = math.max(d1, d2);
            d.xy = d.x < d.y ? d.xy : d.yx;
            d.xz = d.x < d.z ? d.xz : d.zx;
            d.xw = d.x < d.w ? d.xw : d.wx;
            d.yzw = math.min(d.yzw, d2.yzw);
            d.y = math.min(d.y, d.z);
            d.y = math.min(d.y, d.w);
            d.y = math.min(d.y, d2.x);
            return math.sqrt(d.xy);
        }
    }
}
