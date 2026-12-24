// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System.Runtime.CompilerServices;

namespace Unity.Mathematics
{
    public static partial class noise
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float ClassicPerlin3D(float3 Pi0, float3 Pi1, float3 Pf0, float3 Pf1)
        {
            Pi0 = mod289(Pi0);
            Pi1 = mod289(Pi1);

            float4 ix = new float4(Pi0.x, Pi1.x, Pi0.x, Pi1.x);
            float4 iy = new float4(Pi0.y, Pi0.y, Pi1.y, Pi1.y);
            float4 iz0 = new float4(Pi0.z);
            float4 iz1 = new float4(Pi1.z);

            float4 ixy = permute(permute(ix) + iy);
            float4 ixy0 = permute(ixy + iz0);
            float4 ixy1 = permute(ixy + iz1);

            float4 gx0 = ixy0 * (1.0f / 7.0f);
            float4 gy0 = math.frac(math.floor(gx0) * (1.0f / 7.0f)) - 0.5f;
            gx0 = math.frac(gx0);
            float4 gz0 = 0.5f - math.abs(gx0) - math.abs(gy0);
            float4 sz0 = math.step(gz0, new float4(0.0f));
            gx0 -= sz0 * (math.step(0.0f, gx0) - 0.5f);
            gy0 -= sz0 * (math.step(0.0f, gy0) - 0.5f);

            float4 gx1 = ixy1 * (1.0f / 7.0f);
            float4 gy1 = math.frac(math.floor(gx1) * (1.0f / 7.0f)) - 0.5f;
            gx1 = math.frac(gx1);
            float4 gz1 = 0.5f - math.abs(gx1) - math.abs(gy1);
            float4 sz1 = math.step(gz1, new float4(0.0f));
            gx1 -= sz1 * (math.step(0.0f, gx1) - 0.5f);
            gy1 -= sz1 * (math.step(0.0f, gy1) - 0.5f);

            float3 g000 = new float3(gx0.x, gy0.x, gz0.x);
            float3 g100 = new float3(gx0.y, gy0.y, gz0.y);
            float3 g010 = new float3(gx0.z, gy0.z, gz0.z);
            float3 g110 = new float3(gx0.w, gy0.w, gz0.w);
            float3 g001 = new float3(gx1.x, gy1.x, gz1.x);
            float3 g101 = new float3(gx1.y, gy1.y, gz1.y);
            float3 g011 = new float3(gx1.z, gy1.z, gz1.z);
            float3 g111 = new float3(gx1.w, gy1.w, gz1.w);

            float4 norm0 = taylorInvSqrt(new float4(math.dot(g000, g000), math.dot(g010, g010), math.dot(g100, g100), math.dot(g110, g110)));
            g000 *= norm0.x; g010 *= norm0.y; g100 *= norm0.z; g110 *= norm0.w;
            float4 norm1 = taylorInvSqrt(new float4(math.dot(g001, g001), math.dot(g011, g011), math.dot(g101, g101), math.dot(g111, g111)));
            g001 *= norm1.x; g011 *= norm1.y; g101 *= norm1.z; g111 *= norm1.w;

            float n000 = math.dot(g000, Pf0);
            float n100 = math.dot(g100, new float3(Pf1.x, Pf0.yz));
            float n010 = math.dot(g010, new float3(Pf0.x, Pf1.y, Pf0.z));
            float n110 = math.dot(g110, new float3(Pf1.xy, Pf0.z));
            float n001 = math.dot(g001, new float3(Pf0.xy, Pf1.z));
            float n101 = math.dot(g101, new float3(Pf1.x, Pf0.y, Pf1.z));
            float n011 = math.dot(g011, new float3(Pf0.x, Pf1.yz));
            float n111 = math.dot(g111, Pf1);

            float3 fade_xyz = fade(Pf0);
            float4 n_z = math.lerp(new float4(n000, n100, n010, n110), new float4(n001, n101, n011, n111), fade_xyz.z);
            float2 n_yz = math.lerp(n_z.xy, n_z.zw, fade_xyz.y);
            return 2.2f * math.lerp(n_yz.x, n_yz.y, fade_xyz.x);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float cnoise(float3 P)
        {
            float3 Pi0 = math.floor(P);
            float3 Pi1 = Pi0 + 1.0f;
            float3 Pf0 = math.frac(P);
            float3 Pf1 = Pf0 - 1.0f;
            return ClassicPerlin3D(Pi0, Pi1, Pf0, Pf1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float pnoise(float3 P, float3 rep)
        {
            float3 Pi0 = mod(math.floor(P), rep);
            float3 Pi1 = mod(Pi0 + 1.0f, rep);
            float3 Pf0 = math.frac(P);
            float3 Pf1 = Pf0 - 1.0f;
            return ClassicPerlin3D(Pi0, Pi1, Pf0, Pf1);
        }
    }
}
