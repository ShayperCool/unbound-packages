// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System.Runtime.CompilerServices;

namespace Unity.Mathematics
{
    public static partial class noise
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 cellular(float3 P)
        {
            const float K = 0.142857142857f;
            const float Ko = 0.428571428571f;
            const float K2 = 0.020408163265306f; // 1/49
            const float Kz = 0.166666666667f; // 1/6
            const float Kzo = 0.416666666667f; // 5/12
            const float jitter = 1.0f;

            float3 Pi = mod289(math.floor(P));
            float3 Pf = math.frac(P) - 0.5f;
            float3 Pfx = Pf.x + new float3(1.0f, 0.0f, -1.0f);
            float3 Pfy = Pf.y + new float3(1.0f, 0.0f, -1.0f);
            float3 p = permute(Pi.x + new float3(-1.0f, 0.0f, 1.0f));
            float3 p1 = permute(p + Pi.y - 1.0f);
            float3 p2 = permute(p + Pi.y);
            float3 p3 = permute(p + Pi.y + 1.0f);

            float3 p11 = permute(p1 + Pi.z - 1.0f);
            float3 p12 = permute(p1 + Pi.z);
            float3 p13 = permute(p1 + Pi.z + 1.0f);

            float3 p21 = permute(p2 + Pi.z - 1.0f);
            float3 p22 = permute(p2 + Pi.z);
            float3 p23 = permute(p2 + Pi.z + 1.0f);

            float3 p31 = permute(p3 + Pi.z - 1.0f);
            float3 p32 = permute(p3 + Pi.z);
            float3 p33 = permute(p3 + Pi.z + 1.0f);

            float3 ox11 = math.frac(p11 * K) - Ko;
            float3 oy11 = mod7(math.floor(p11 * K)) * K - Ko;
            float3 oz11 = math.floor(p11 * K2) * Kz - Kzo;

            float3 ox12 = math.frac(p12 * K) - Ko;
            float3 oy12 = mod7(math.floor(p12 * K)) * K - Ko;
            float3 oz12 = math.floor(p12 * K2) * Kz - Kzo;

            float3 ox13 = math.frac(p13 * K) - Ko;
            float3 oy13 = mod7(math.floor(p13 * K)) * K - Ko;
            float3 oz13 = math.floor(p13 * K2) * Kz - Kzo;

            float3 ox21 = math.frac(p21 * K) - Ko;
            float3 oy21 = mod7(math.floor(p21 * K)) * K - Ko;
            float3 oz21 = math.floor(p21 * K2) * Kz - Kzo;

            float3 ox22 = math.frac(p22 * K) - Ko;
            float3 oy22 = mod7(math.floor(p22 * K)) * K - Ko;
            float3 oz22 = math.floor(p22 * K2) * Kz - Kzo;

            float3 ox23 = math.frac(p23 * K) - Ko;
            float3 oy23 = mod7(math.floor(p23 * K)) * K - Ko;
            float3 oz23 = math.floor(p23 * K2) * Kz - Kzo;

            float3 ox31 = math.frac(p31 * K) - Ko;
            float3 oy31 = mod7(math.floor(p31 * K)) * K - Ko;
            float3 oz31 = math.floor(p31 * K2) * Kz - Kzo;

            float3 ox32 = math.frac(p32 * K) - Ko;
            float3 oy32 = mod7(math.floor(p32 * K)) * K - Ko;
            float3 oz32 = math.floor(p32 * K2) * Kz - Kzo;

            float3 ox33 = math.frac(p33 * K) - Ko;
            float3 oy33 = mod7(math.floor(p33 * K)) * K - Ko;
            float3 oz33 = math.floor(p33 * K2) * Kz - Kzo;

            float3 dx11 = Pfx + jitter * ox11;
            float3 dy11 = Pfy.x + jitter * oy11;
            float3 dz11 = Pf.z + 1.0f + jitter * oz11;
            float3 d11 = dx11 * dx11 + dy11 * dy11 + dz11 * dz11;

            float3 dx12 = Pfx + jitter * ox12;
            float3 dy12 = Pfy.x + jitter * oy12;
            float3 dz12 = Pf.z + jitter * oz12;
            float3 d12 = dx12 * dx12 + dy12 * dy12 + dz12 * dz12;

            float3 dx13 = Pfx + jitter * ox13;
            float3 dy13 = Pfy.x + jitter * oy13;
            float3 dz13 = Pf.z - 1.0f + jitter * oz13;
            float3 d13 = dx13 * dx13 + dy13 * dy13 + dz13 * dz13;

            float3 dx21 = Pfx + jitter * ox21;
            float3 dy21 = Pfy.y + jitter * oy21;
            float3 dz21 = Pf.z + 1.0f + jitter * oz21;
            float3 d21 = dx21 * dx21 + dy21 * dy21 + dz21 * dz21;

            float3 dx22 = Pfx + jitter * ox22;
            float3 dy22 = Pfy.y + jitter * oy22;
            float3 dz22 = Pf.z + jitter * oz22;
            float3 d22 = dx22 * dx22 + dy22 * dy22 + dz22 * dz22;

            float3 dx23 = Pfx + jitter * ox23;
            float3 dy23 = Pfy.y + jitter * oy23;
            float3 dz23 = Pf.z - 1.0f + jitter * oz23;
            float3 d23 = dx23 * dx23 + dy23 * dy23 + dz23 * dz23;

            float3 dx31 = Pfx + jitter * ox31;
            float3 dy31 = Pfy.z + jitter * oy31;
            float3 dz31 = Pf.z + 1.0f + jitter * oz31;
            float3 d31 = dx31 * dx31 + dy31 * dy31 + dz31 * dz31;

            float3 dx32 = Pfx + jitter * ox32;
            float3 dy32 = Pfy.z + jitter * oy32;
            float3 dz32 = Pf.z + jitter * oz32;
            float3 d32 = dx32 * dx32 + dy32 * dy32 + dz32 * dz32;

            float3 dx33 = Pfx + jitter * ox33;
            float3 dy33 = Pfy.z + jitter * oy33;
            float3 dz33 = Pf.z - 1.0f + jitter * oz33;
            float3 d33 = dx33 * dx33 + dy33 * dy33 + dz33 * dz33;

            float3 d1a = math.min(d11, d12);
            d12 = math.max(d11, d12);
            d11 = math.min(d1a, d13);
            d13 = math.max(d1a, d13);
            d12 = math.min(d12, d13);

            float3 d2a = math.min(d21, d22);
            d22 = math.max(d21, d22);
            d21 = math.min(d2a, d23);
            d23 = math.max(d2a, d23);
            d22 = math.min(d22, d23);

            float3 d3a = math.min(d31, d32);
            d32 = math.max(d31, d32);
            d31 = math.min(d3a, d33);
            d33 = math.max(d3a, d33);
            d32 = math.min(d32, d33);

            float3 da = math.min(d11, d21);
            d21 = math.max(d11, d21);
            d11 = math.min(da, d31);
            d31 = math.max(da, d31);
            d11.xy = d11.x < d11.y ? d11.xy : d11.yx;
            d11.xz = d11.x < d11.z ? d11.xz : d11.zx;
            d12 = math.min(d12, d21);
            d12 = math.min(d12, d22);
            d12 = math.min(d12, d31);
            d12 = math.min(d12, d32);
            d11.yz = math.min(d11.yz, d12.xy);
            d11.y = math.min(d11.y, d12.z);
            d11.y = math.min(d11.y, d11.z);
            return math.sqrt(d11.xy);
        }
    }
}
