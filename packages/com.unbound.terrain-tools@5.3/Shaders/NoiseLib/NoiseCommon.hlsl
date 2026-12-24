#ifndef NOISE_COMMON_INC
#define NOISE_COMMON_INC

float cubic(float t) { return t * t * (3.0 - 2.0 * t); }
float2 cubic(float2 t) { return t * t * (3.0 - 2.0 * t); }
float3 cubic(float3 t) { return t * t * (3.0 - 2.0 * t); }
float4 cubic(float4 t) { return t * t * (3.0 - 2.0 * t); }

float quintic(float t) { return t * t * t * (t * (t * 6.0 - 15.0) + 10.0); }
float2 quintic(float2 t) { return t * t * t * (t * (t * 6.0 - 15.0) + 10.0); }
float3 quintic(float3 t) { return t * t * t * (t * (t * 6.0 - 15.0) + 10.0); }
float4 quintic(float4 t) { return t * t * t * (t * (t * 6.0 - 15.0) + 10.0); }

float hash(float n)
{
    return frac(sin(n * 127.1) * 43758.5453123);
}

float hash(float2 p)
{
    return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123);
}

float hash(float3 p)
{
    return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453123);
}

float hash(float4 p)
{
    return frac(sin(dot(p, float4(127.1, 311.7, 74.7, 269.5))) * 43758.5453123);
}

float2 hash22(float2 p)
{
    float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.xx + p3.yz) * p3.zy);
}

float3 hash33(float3 p3)
{
    p3 = frac(p3 * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yxz + 33.33);
    return frac((p3.xxy + p3.yxx) * p3.zyx);
}

#endif
