// MIT License - Copyright (c) 2026 Unbound Contributors
// Clean-room HLSL standard helper library for Unbound Cinemachine Editor waveform rendering.
#ifndef UNBOUND_CINEMACHINE_STDLIB_HLSL
#define UNBOUND_CINEMACHINE_STDLIB_HLSL

#define PI 3.14159265359
#define HALF_MAX 65504.0
#define EPSILON 1.0e-4

struct AttributesDefault
{
    float3 vertex : POSITION;
};

struct VaryingsDefault
{
    float4 vertex : SV_POSITION;
    float2 texcoord : TEXCOORD0;
};

float2 TransformTriangleVertexToUV(float2 vertex)
{
    return (vertex + 1.0) * 0.5;
}

VaryingsDefault VertDefault(AttributesDefault v)
{
    VaryingsDefault o;
    o.vertex = float4(v.vertex.xy, 0.0, 1.0);
    o.texcoord = TransformTriangleVertexToUV(v.vertex.xy);
#if UNITY_UV_STARTS_AT_TOP
    o.texcoord = o.texcoord * float2(1.0, -1.0) + float2(0.0, 1.0);
#endif
    return o;
}

float3 LinearToSRGB(float3 c)
{
    float3 sRGBLo = c * 12.92;
    float3 sRGBHi = (pow(max(abs(c), 1.192092896e-07), float3(1.0 / 2.4, 1.0 / 2.4, 1.0 / 2.4)) * 1.055) - 0.055;
    return float3(c.r <= 0.0031308 ? sRGBLo.r : sRGBHi.r,
                  c.g <= 0.0031308 ? sRGBLo.g : sRGBHi.g,
                  c.b <= 0.0031308 ? sRGBLo.b : sRGBHi.b);
}

float3 SRGBToLinear(float3 c)
{
    float3 linearLo = c / 12.92;
    float3 linearHi = pow(max(abs((c + 0.055) / 1.055), 1.192092896e-07), float3(2.4, 2.4, 2.4));
    return float3(c.r <= 0.04045 ? linearLo.r : linearHi.r,
                  c.g <= 0.04045 ? linearLo.g : linearHi.g,
                  c.b <= 0.04045 ? linearLo.b : linearHi.b);
}

float Luminance(float3 linearRgb)
{
    return dot(linearRgb, float3(0.2126729, 0.7151522, 0.0721750));
}

#endif // UNBOUND_CINEMACHINE_STDLIB_HLSL
