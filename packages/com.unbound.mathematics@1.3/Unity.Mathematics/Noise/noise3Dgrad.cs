// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System.Runtime.CompilerServices;

namespace Unity.Mathematics
{
    public static partial class noise
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float snoise(float3 v, out float3 gradient)
        {
            const float C_x = 1.0f / 6.0f;
            const float C_y = 1.0f / 3.0f;

            float3 i = math.floor(v + (v.x + v.y + v.z) * C_y);
            float3 x0 = v - i + (i.x + i.y + i.z) * C_x;

            float3 g = math.step(x0.yzx, x0.xyz);
            float3 l = 1.0f - g;
            float3 i1 = math.min(g.xyz, l.zxy);
            float3 i2 = math.max(g.xyz, l.zxy);

            float3 x1 = x0 - i1 + C_x;
            float3 x2 = x0 - i2 + C_y;
            float3 x3 = x0 - 0.5f;

            i = mod289(i);
            float4 p = permute(permute(permute(
                i.z + new float4(0.0f, i1.z, i2.z, 1.0f))
                + i.y + new float4(0.0f, i1.y, i2.y, 1.0f))
                + i.x + new float4(0.0f, i1.x, i2.x, 1.0f));

            const float n_ = 1.0f / 7.0f;
            float4 j = p - 49.0f * math.floor(p * n_ * n_);

            float4 x_ = math.floor(j * n_);
            float4 y_ = math.floor(j - 7.0f * x_);

            float4 x = x_ * (2.0f * n_) + (0.5f * n_ - 1.0f);
            float4 y = y_ * (2.0f * n_) + (0.5f * n_ - 1.0f);
            float4 h = 1.0f - math.abs(x) - math.abs(y);

            float4 b0 = new float4(x.xy, y.xy);
            float4 b1 = new float4(x.zw, y.zw);

            float4 s0 = math.floor(b0) * 2.0f + 1.0f;
            float4 s1 = math.floor(b1) * 2.0f + 1.0f;
            float4 sh = -math.step(h, new float4(0.0f));

            float4 a0 = b0.xzyw + s0.xzyw * sh.xxyy;
            float4 a1 = b1.xzyw + s1.xzyw * sh.zzww;

            float3 p0 = new float3(a0.xy, h.x);
            float3 p1 = new float3(a0.zw, h.y);
            float3 p2 = new float3(a1.xy, h.z);
            float3 p3 = new float3(a1.zw, h.w);

            float4 norm = taylorInvSqrt(new float4(math.dot(p0, p0), math.dot(p1, p1), math.dot(p2, p2), math.dot(p3, p3)));
            p0 *= norm.x;
            p1 *= norm.y;
            p2 *= norm.z;
            p3 *= norm.w;

            float4 m = math.max(0.6f - new float4(math.dot(x0, x0), math.dot(x1, x1), math.dot(x2, x2), math.dot(x3, x3)), 0.0f);
            float4 m2 = m * m;
            float4 m3 = m2 * m;
            float4 m4 = m2 * m2;

            float4 px = new float4(math.dot(p0, x0), math.dot(p1, x1), math.dot(p2, x2), math.dot(p3, x3));
            float4 temp = -8.0f * m3 * px;
            gradient = 42.0f * (
                m4.x * p0 + m4.y * p1 + m4.z * p2 + m4.w * p3 +
                temp.x * x0 + temp.y * x1 + temp.z * x2 + temp.w * x3);

            return 42.0f * math.dot(m4, px);
        }
    }
}
