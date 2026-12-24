#ifndef UNBOUND_RR_TRANSFORM_HLSL
#define UNBOUND_RR_TRANSFORM_HLSL

float3 RRTransformPoint(float4x4 m, float3 p)
{
    return mul(m, float4(p, 1.0f)).xyz;
}

float3 RRTransformVector(float4x4 m, float3 v)
{
    return mul((float3x3)m, v);
}

#endif
