// MIT License - Clean-room Unbound Universal RP scalar/vector type helpers.
#ifndef UNBOUND_URP_UNITY_TYPES_INCLUDED
#define UNBOUND_URP_UNITY_TYPES_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

#define URP_SURFACE_OPAQUE      0
#define URP_SURFACE_TRANSPARENT 1
#define URP_WORKFLOW_SPECULAR   0
#define URP_WORKFLOW_METALLIC   1

half3 UrpToHalf3(float3 v)
{
    return (half3)v;
}

half4 UrpToHalf4(float4 v)
{
    return (half4)v;
}

half UrpSafeSaturate(half v)
{
    return saturate(v);
}

float3 UrpSafeFloat3(half3 v)
{
    return (float3)v;
}

#endif
