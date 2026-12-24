// MIT License - Clean-room Unbound Universal RP Meta pass shared implementation.
#ifndef UNBOUND_URP_UNIVERSAL_META_PASS_INCLUDED
#define UNBOUND_URP_UNIVERSAL_META_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceData.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/BRDF.hlsl"

bool4 unity_MetaVertexControl;
bool4 unity_MetaFragmentControl;
float unity_OneOverOutputBoost;
float unity_MaxOutputValue;

struct Attributes
{
    float4 positionOS   : POSITION;
    float3 normalOS     : NORMAL;
    float2 uv0          : TEXCOORD0;
    float2 uv1          : TEXCOORD1;
    float2 uv2          : TEXCOORD2;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS   : SV_POSITION;
    float2 uv           : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

float4 UniversalMetaVertexPosition(float4 positionOS, float2 uv1, float2 uv2)
{
    return MetaVertexPosition(positionOS, uv1, uv2, unity_LightmapST, unity_DynamicLightmapST);
}

half4 UniversalMetaFragment(MetaInput input)
{
    half4 res = half4(0.0h, 0.0h, 0.0h, 1.0h);
    if (unity_MetaFragmentControl.x)
    {
        float boost = (unity_OneOverOutputBoost > 0.0) ? unity_OneOverOutputBoost : 1.0;
        float maxOut = (unity_MaxOutputValue > 0.0) ? unity_MaxOutputValue : 1.0;
        res.rgb = (half3)clamp(PositivePow((float3)input.Albedo, boost), 0.0, maxOut);
    }
    else if (unity_MetaFragmentControl.y)
    {
        res.rgb = input.Emission;
    }
    else
    {
        res.rgb = input.Albedo + input.Emission;
    }
    return res;
}

Varyings UniversalVertexMeta(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    output.positionCS = UniversalMetaVertexPosition(input.positionOS, input.uv1, input.uv2);
    output.uv = input.uv0;
    return output;
}

half4 EvaluateUniversalMetaSimple(SurfaceData surfaceData)
{
    MetaInput metaInput;
    metaInput.Albedo = surfaceData.albedo + surfaceData.specular * 0.5h;
    metaInput.Emission = surfaceData.emission;
    return UniversalMetaFragment(metaInput);
}

half4 EvaluateUniversalMetaLit(SurfaceData surfaceData)
{
    BRDFData brdfData;
    InitializeBRDFData(surfaceData, brdfData);
    MetaInput metaInput;
    metaInput.Albedo = brdfData.diffuse + brdfData.specular * brdfData.roughness * 0.5h;
    metaInput.Emission = surfaceData.emission;
    return UniversalMetaFragment(metaInput);
}

#endif
