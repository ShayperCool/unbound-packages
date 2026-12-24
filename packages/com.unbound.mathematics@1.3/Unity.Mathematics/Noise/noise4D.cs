// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System.Runtime.CompilerServices;

namespace Unity.Mathematics
{
    public static partial class noise
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float snoise(float4 v)
        {
            const float C_x = 0.138196601125011f;  // (5 - sqrt(5)) / 20
            const float C_y = 0.276393202250021f;  // 2 * C_x
            const float C_z = 0.414589803375032f;  // 3 * C_x
            const float C_w = -0.447213595499958f; // -1 + 4 * C_x
            const float F4 = 0.309016994374947451f; // (sqrt(5) - 1) / 4

            float4 i = math.floor(v + math.dot(v, new float4(F4)));
            float4 x0 = v - i + math.dot(i, new float4(C_x));

            float4 i0 = default;
            float3 isX = math.step(x0.yzw, x0.xxx);
            float3 isYZ = math.step(x0.zww, x0.yyz);
            i0.x = isX.x + isX.y + isX.z;
            i0.yzw = 1.0f - isX;
            i0.y += isYZ.x + isYZ.y;
            i0.zw += 1.0f - isYZ.xy;
            i0.z += isYZ.z;
            i0.w += 1.0f - isYZ.z;

            float4 i3 = math.saturate(i0);
            float4 i2 = math.saturate(i0 - 1.0f);
            float4 i1 = math.saturate(i0 - 2.0f);

            float4 x1 = x0 - i1 + C_x;
            float4 x2 = x0 - i2 + C_y;
            float4 x3 = x0 - i3 + C_z;
            float4 x4 = x0 + C_w;

            i = mod289(i);
            float j0 = permute(permute(permute(permute(i.w) + i.z) + i.y) + i.x);
            float4 j1 = permute(permute(permute(permute(
                i.w + new float4(i1.w, i2.w, i3.w, 1.0f))
                + i.z + new float4(i1.z, i2.z, i3.z, 1.0f))
                + i.y + new float4(i1.y, i2.y, i3.y, 1.0f))
                + i.x + new float4(i1.x, i2.x, i3.x, 1.0f));

            float4 ip = new float4(1.0f / 294.0f, 1.0f / 49.0f, 1.0f / 7.0f, 0.0f);

            float4 p0 = grad4(j0, ip);
            float4 p1 = grad4(j1.x, ip);
            float4 p2 = grad4(j1.y, ip);
            float4 p3 = grad4(j1.z, ip);
            float4 p4 = grad4(j1.w, ip);

            float4 norm = taylorInvSqrt(new float4(math.dot(p0, p0), math.dot(p1, p1), math.dot(p2, p2), math.dot(p3, p3)));
            p0 *= norm.x;
            p1 *= norm.y;
            p2 *= norm.z;
            p3 *= norm.w;
            p4 *= taylorInvSqrt(math.dot(p4, p4));

            float3 m0 = math.max(0.6f - new float3(math.dot(x0, x0), math.dot(x1, x1), math.dot(x2, x2)), 0.0f);
            float2 m1 = math.max(0.6f - new float2(math.dot(x3, x3), math.dot(x4, x4)), 0.0f);
            m0 = m0 * m0;
            m1 = m1 * m1;

            return 49.0f * (
                math.dot(m0 * m0, new float3(math.dot(p0, x0), math.dot(p1, x1), math.dot(p2, x2))) +
                math.dot(m1 * m1, new float2(math.dot(p3, x3), math.dot(p4, x4))));
        }
    }
}
