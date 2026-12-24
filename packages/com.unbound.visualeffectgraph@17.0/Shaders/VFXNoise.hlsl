#ifndef UNBOUND_VFX_NOISE_HLSL
#define UNBOUND_VFX_NOISE_HLSL

// Clean-room Value, Perlin, Cellular, Curl, and Voronoi noise matching Unbound's CPU VFXNoise.cs
// C2 quintic Hermite interpolation: f(t) = 6t^5 - 15t^4 + 10t^3

float Interpolation_C2(float x) { return x * x * x * (x * (x * 6.0f - 15.0f) + 10.0f); }
float2 Interpolation_C2(float2 x) { return x * x * x * (x * (x * 6.0f - 15.0f) + 10.0f); }
float3 Interpolation_C2(float3 x) { return x * x * x * (x * (x * 6.0f - 15.0f) + 10.0f); }

float Interpolation_C2_Deriv(float x) { return x * x * (x * (x * 30.0f - 60.0f) + 30.0f); }
float2 Interpolation_C2_Deriv(float2 x) { return x * x * (x * (x * 30.0f - 60.0f) + 30.0f); }
float3 Interpolation_C2_Deriv(float3 x) { return x * x * (x * (x * 30.0f - 60.0f) + 30.0f); }

float4 VFXNoiseCorners2(float2 cell)
{
    const float domain = 71.0f;
    float4 p = float4(cell.xy, cell.xy + 1.0f);
    p -= floor(p * (1.0f / domain)) * domain;
    p += float4(26.0f, 161.0f, 26.0f, 161.0f);
    p *= p;
    return p.xzxz * p.yyww;
}

float4 VFXNoiseHash2(float2 cell)
{
    return frac(VFXNoiseCorners2(cell) * (1.0f / 951.135664f));
}

void VFXNoiseHash2Dual(float2 cell, out float4 hashA, out float4 hashB)
{
    float4 p = VFXNoiseCorners2(cell);
    hashA = frac(p * (1.0f / 951.135664f));
    hashB = frac(p * (1.0f / 642.949883f));
}

void VFXNoiseHash3(float3 cell, out float4 low, out float4 high)
{
    const float domain = 69.0f;
    float3 c = cell - floor(cell * (1.0f / domain)) * domain;
    float3 next = step(c, domain - 1.5f) * (c + 1.0f);
    float4 p = float4(c.xy, next.xy) + float4(50.0f, 161.0f, 50.0f, 161.0f);
    p *= p;
    float4 prod = p.xzxz * p.yyww;
    low = frac(prod * (1.0f / (635.298681f + c.z * 48.500388f)));
    high = frac(prod * (1.0f / (635.298681f + next.z * 48.500388f)));
}

void VFXNoiseHash3Triple(float3 cell, out float4 low0, out float4 low1, out float4 low2, out float4 high0, out float4 high1, out float4 high2)
{
    const float domain = 69.0f;
    float3 c = cell - floor(cell * (1.0f / domain)) * domain;
    float3 next = step(c, domain - 1.5f) * (c + 1.0f);
    float4 p = float4(c.xy, next.xy) + float4(50.0f, 161.0f, 50.0f, 161.0f);
    p *= p;
    float4 prod = p.xzxz * p.yyww;
    low0 = frac(prod * (1.0f / (635.298681f + c.z * 48.500388f)));
    high0 = frac(prod * (1.0f / (635.298681f + next.z * 48.500388f)));
    low1 = frac(prod * (1.0f / (682.357502f + c.z * 65.294118f)));
    high1 = frac(prod * (1.0f / (682.357502f + next.z * 65.294118f)));
    low2 = frac(prod * (1.0f / (668.926525f + c.z * 63.934599f)));
    high2 = frac(prod * (1.0f / (668.926525f + next.z * 63.934599f)));
}

// Value Noise matching VFXNoise.cs
float2 GenerateValueNoise1D(float c)
{
    float i = floor(c);
    float f = c - i;
    float a = i - floor(i * (1.0f / 71.0f)) * 71.0f + 26.0f;
    float b = i + 1.0f - floor((i + 1.0f) * (1.0f / 71.0f)) * 71.0f + 26.0f;
    const float row = 161.0f * 161.0f;
    float h0 = frac(a * a * row * (1.0f / 951.135664f));
    float h1 = frac(b * b * row * (1.0f / 951.135664f));
    float delta = h1 - h0;
    return float2(h0 + delta * Interpolation_C2(f), delta * Interpolation_C2_Deriv(f));
}

float3 GenerateValueNoise2D(float2 c)
{
    float2 i = floor(c);
    float2 f = c - i;
    float4 hash = VFXNoiseHash2(i);
    float2 b = Interpolation_C2(f);
    float2 db = Interpolation_C2_Deriv(f);
    float4 res = lerp(hash.xyxz, hash.zwyw, b.yyxx);
    float dx = res.y - res.x;
    float dy = res.w - res.z;
    return float3(res.x + dx * b.x, dx * db.x, dy * db.y);
}

float4 GenerateValueNoise3D(float3 c)
{
    float3 i = floor(c);
    float3 f = c - i;
    float4 low, high;
    VFXNoiseHash3(i, low, high);
    float3 b = Interpolation_C2(f);
    float3 db = Interpolation_C2_Deriv(f);
    float4 res0 = lerp(low, high, b.z);
    float4 res1 = lerp(res0.xyxz, res0.zwyw, b.yyxx);
    float4 res3 = lerp(float4(low.xy, high.xy), float4(low.zw, high.zw), b.y);
    float r4x = lerp(res3.x, res3.y, b.x);
    float r4y = lerp(res3.z, res3.w, b.x);
    float dx = res1.y - res1.x;
    float dy = res1.w - res1.z;
    float dz = r4y - r4x;
    return float4(res1.x + dx * b.x, dx * db.x, dy * db.y, dz * db.z);
}

// Perlin Gradient Noise
float3 VFXGradientNoise2D(float2 c)
{
    float2 i = floor(c);
    float2 f = c - i;
    float2 g = f - 1.0f;
    float4 hx, hy;
    VFXNoiseHash2Dual(i, hx, hy);
    float4 gx = hx - 0.49999f;
    float4 gy = hy - 0.49999f;
    float4 invLen = rsqrt(gx * gx + gy * gy);
    gx *= invLen;
    gy *= invLen;
    float4 d = gx * float4(f.x, g.x, f.x, g.x) + gy * float4(f.y, f.y, g.y, g.y);
    float3 p0 = float3(d.x, gx.x, gy.x);
    float3 p1 = float3(d.y, gx.y, gy.y);
    float3 p2 = float3(d.z, gx.z, gy.z);
    float3 p3 = float3(d.w, gx.w, gy.w);
    float3 k0 = p1 - p0;
    float3 k1 = p2 - p0;
    float3 k2 = p3 - p2 - k0;
    float2 b = Interpolation_C2(f);
    float2 db = Interpolation_C2_Deriv(f);
    float3 res = p0 + b.x * k0 + b.y * (k1 + b.x * k2);
    res.y += db.x * (k0.x + b.y * k2.x);
    res.z += db.y * (k1.x + b.x * k2.x);
    return res;
}

float2 GeneratePerlinNoise1D(float c)
{
    float3 r = VFXGradientNoise2D(float2(c, 0.0f));
    return r.xy * 2.0f;
}

float3 GeneratePerlinNoise2D(float2 c)
{
    return VFXGradientNoise2D(c) * 1.414213562373095f;
}

float4 GeneratePerlinNoise3D(float3 c)
{
    float3 i = floor(c);
    float3 f = c - i;
    float3 g = f - 1.0f;
    float4 lx, ly, lz, hx, hy, hz;
    VFXNoiseHash3Triple(i, lx, ly, lz, hx, hy, hz);
    lx -= 0.49999f; ly -= 0.49999f; lz -= 0.49999f;
    hx -= 0.49999f; hy -= 0.49999f; hz -= 0.49999f;
    float4 ln = rsqrt(lx * lx + ly * ly + lz * lz);
    float4 hn = rsqrt(hx * hx + hy * hy + hz * hz);
    lx *= ln; ly *= ln; lz *= ln;
    hx *= hn; hy *= hn; hz *= hn;

    float4 dl = lx * float4(f.x, g.x, f.x, g.x) + ly * float4(f.y, f.y, g.y, g.y) + lz * f.z;
    float4 dh = hx * float4(f.x, g.x, f.x, g.x) + hy * float4(f.y, f.y, g.y, g.y) + hz * g.z;

    float3 b = Interpolation_C2(f);
    float3 db = Interpolation_C2_Deriv(f);

    float4 d01 = lerp(dl, dh, b.z);
    float2 d0 = lerp(d01.xz, d01.yw, b.x);
    float val = lerp(d0.x, d0.y, b.y);

    float4 gx0 = lerp(lx, hx, b.z);
    float4 gy0 = lerp(ly, hy, b.z);
    float4 gz0 = lerp(lz, hz, b.z);
    float gx = lerp(lerp(gx0.x, gx0.y, b.x), lerp(gx0.z, gx0.w, b.x), b.y);
    float gy = lerp(lerp(gy0.x, gy0.y, b.x), lerp(gy0.z, gy0.w, b.x), b.y);
    float gz = lerp(lerp(gz0.x, gz0.y, b.x), lerp(gz0.z, gz0.w, b.x), b.y);

    float dValDx = lerp(d01.y - d01.x, d01.w - d01.z, b.y) * db.x;
    float dValDy = (d0.y - d0.x) * db.y;
    float2 dl2 = lerp(dl.xz, dl.yw, b.x);
    float2 dh2 = lerp(dh.xz, dh.yw, b.x);
    float dValDz = (lerp(dh2.x, dh2.y, b.y) - lerp(dl2.x, dl2.y, b.y)) * db.z;

    return float4(val, gx + dValDx, gy + dValDy, gz + dValDz) * 1.1547005383792515f;
}

// Cellular Noise
float2 GenerateCellularNoise1D(float p)
{
    float i = floor(p);
    float f = p - i;
    float minD = 8.0f;
    float deriv = 0.0f;
    [unroll]
    for (int x = -1; x <= 1; x++)
    {
        float4 h = VFXNoiseHash2(float2(i + (float)x, 0.0f));
        float diff = (float)x + h.x - f;
        float d = abs(diff);
        if (d < minD) { minD = d; deriv = -sign(diff); }
    }
    return float2(minD, deriv);
}

float3 GenerateCellularNoise2D(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    float minD = 8.0f;
    float2 bestDiff = float2(0.0f, 0.0f);
    [unroll]
    for (int y = -1; y <= 1; y++)
    {
        [unroll]
        for (int x = -1; x <= 1; x++)
        {
            float2 g = float2((float)x, (float)y);
            float4 hx, hy;
            VFXNoiseHash2Dual(i + g, hx, hy);
            float2 diff = g + float2(hx.x, hy.x) - f;
            float d = dot(diff, diff);
            if (d < minD) { minD = d; bestDiff = diff; }
        }
    }
    float dist = sqrt(minD);
    return float3(dist, -bestDiff / max(dist, 1e-5f));
}

float4 GenerateCellularNoise3D(float3 p)
{
    float3 i = floor(p);
    float3 f = p - i;
    float minD = 8.0f;
    float3 bestDiff = float3(0.0f, 0.0f, 0.0f);
    [unroll]
    for (int z = -1; z <= 1; z++)
    {
        [unroll]
        for (int y = -1; y <= 1; y++)
        {
            [unroll]
            for (int x = -1; x <= 1; x++)
            {
                float3 g = float3((float)x, (float)y, (float)z);
                float4 l0, l1, l2, h0, h1, h2;
                VFXNoiseHash3Triple(i + g, l0, l1, l2, h0, h1, h2);
                float3 diff = g + float3(l0.x, l1.x, l2.x) - f;
                float d = dot(diff, diff);
                if (d < minD) { minD = d; bestDiff = diff; }
            }
        }
    }
    float dist = sqrt(minD);
    return float4(dist, -bestDiff / max(dist, 1e-5f));
}

float GenerateVoroNoise(float2 x, float u, float v)
{
    float2 p = floor(x);
    float2 f = x - p;
    float k = 1.0f + 63.0f * pow(1.0f - v, 4.0f);
    float va = 0.0f;
    float wt = 0.0f;
    [unroll]
    for (int j = -2; j <= 2; j++)
    {
        [unroll]
        for (int i = -2; i <= 2; i++)
        {
            float2 g = float2((float)i, (float)j);
            float4 hx, hy;
            VFXNoiseHash2Dual(p + g, hx, hy);
            float3 o = float3(hx.x, hy.x, hx.y) * float3(u, u, 1.0f);
            float2 r = g - f + o.xy;
            float d = dot(r, r);
            float ww = pow(1.0f - smoothstep(0.0f, 1.414f, sqrt(d)), k);
            va += o.z * ww;
            wt += ww;
        }
    }
    return va / max(wt, 1e-5f);
}

#define NOISE_TEMPLATE(name, retType, argType, genFunc) \
retType name(argType pos, float frequency, int octaves, float roughness, float lacunarity) \
{ \
    retType res = (retType)0; \
    float amp = 1.0f; \
    float norm = 0.0f; \
    float freq = frequency; \
    for (int o = 0; o < octaves; o++) \
    { \
        res += genFunc(pos * freq) * amp; \
        norm += amp; \
        amp *= roughness; \
        freq *= lacunarity; \
    } \
    return res / max(norm, 1e-5f); \
}

#define CURL_NOISE_2D_TEMPLATE(name, fbmFunc) \
float2 name(float2 pos, float frequency, int octaves, float roughness, float lacunarity) \
{ \
    float3 n = fbmFunc(pos, frequency, octaves, roughness, lacunarity); \
    return float2(n.z, -n.y); \
}

#define CURL_NOISE_3D_TEMPLATE(name, fbmFunc) \
float3 name(float3 pos, float frequency, int octaves, float roughness, float lacunarity) \
{ \
    float4 n1 = fbmFunc(pos, frequency, octaves, roughness, lacunarity); \
    float4 n2 = fbmFunc(pos + float3(0.0f, 0.0f, 100.0f), frequency, octaves, roughness, lacunarity); \
    float4 n3 = fbmFunc(pos + float3(0.0f, 0.0f, 200.0f), frequency, octaves, roughness, lacunarity); \
    return float3(n3.z - n2.w, n1.w - n3.y, n2.y - n1.z); \
}

NOISE_TEMPLATE(ValueNoise1D, float2, float, GenerateValueNoise1D)
NOISE_TEMPLATE(ValueNoise2D, float3, float2, GenerateValueNoise2D)
NOISE_TEMPLATE(ValueNoise3D, float4, float3, GenerateValueNoise3D)
NOISE_TEMPLATE(PerlinNoise1D, float2, float, GeneratePerlinNoise1D)
NOISE_TEMPLATE(PerlinNoise2D, float3, float2, GeneratePerlinNoise2D)
NOISE_TEMPLATE(PerlinNoise3D, float4, float3, GeneratePerlinNoise3D)
NOISE_TEMPLATE(CellularNoise1D, float2, float, GenerateCellularNoise1D)
NOISE_TEMPLATE(CellularNoise2D, float3, float2, GenerateCellularNoise2D)
NOISE_TEMPLATE(CellularNoise3D, float4, float3, GenerateCellularNoise3D)

CURL_NOISE_2D_TEMPLATE(ValueCurlNoise2D, ValueNoise2D)
CURL_NOISE_3D_TEMPLATE(ValueCurlNoise3D, ValueNoise3D)
CURL_NOISE_2D_TEMPLATE(PerlinCurlNoise2D, PerlinNoise2D)
CURL_NOISE_3D_TEMPLATE(PerlinCurlNoise3D, PerlinNoise3D)
CURL_NOISE_2D_TEMPLATE(CellularCurlNoise2D, CellularNoise2D)
CURL_NOISE_3D_TEMPLATE(CellularCurlNoise3D, CellularNoise3D)

#endif // UNBOUND_VFX_NOISE_HLSL
