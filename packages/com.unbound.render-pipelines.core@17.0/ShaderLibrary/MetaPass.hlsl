// Clean-room lightmap baking meta pass helpers for ShaderLibrary/MetaPass.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_METAPASS_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_METAPASS_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

CBUFFER_START(UnityMetaPass)
    bool4 unity_MetaVertexControl;
    bool4 unity_MetaFragmentControl;
    float unity_OneOverOutputBoost;
    float unity_MaxOutputValue;
    float unity_UseLinearSpace;
CBUFFER_END

struct UnityMetaInput
{
    float3 Albedo;
    float3 Emission;
    float3 SpecularColor;
};

float4 UnityMetaVertexPosition(float3 vertex, float2 uv1, float2 uv2, float4 lightmapST, float4 dynlightmapST)
{
    if (unity_MetaVertexControl.x)
    {
        vertex.xy = uv1 * lightmapST.xy + lightmapST.zw;
        vertex.z = vertex.z > 0.0 ? REAL_MIN : 0.0;
    }
    if (unity_MetaVertexControl.y)
    {
        vertex.xy = uv2 * dynlightmapST.xy + dynlightmapST.zw;
        vertex.z = vertex.z > 0.0 ? REAL_MIN : 0.0;
    }
    return mul(UNITY_MATRIX_VP, float4(vertex, 1.0));
}

float4 UnityMetaFragment(UnityMetaInput IN)
{
    float4 res = float4(0.0, 0.0, 0.0, 1.0);
    if (unity_MetaFragmentControl.x)
    {
        res = float4(IN.Albedo, 1.0);
        res.rgb = clamp(PositivePow(res.rgb, saturate(unity_OneOverOutputBoost)), 0.0, unity_MaxOutputValue);
    }
    if (unity_MetaFragmentControl.y)
    {
        res = float4(IN.Emission, 1.0);
    }
    return res;
}

#endif
