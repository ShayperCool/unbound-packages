#ifndef UNBOUND_URP_META_INPUT_INCLUDED
#define UNBOUND_URP_META_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

struct MetaInput
{
    half3 Albedo;
    half3 Emission;
};

float4 MetaVertexPosition(float4 positionOS, float2 uv1, float2 uv2, float4 uv1ST, float4 uv2ST)
{
    float3 pos = positionOS.xyz;
    pos.xy = uv1 * uv1ST.xy + uv1ST.zw;
    pos.z = pos.z > 0.0 ? 1.0e-4 : 0.0;
    return TransformWorldToHClip(pos);
}

half4 MetaFragment(MetaInput input)
{
    return half4(input.Albedo + input.Emission, 1.0h);
}

#endif
