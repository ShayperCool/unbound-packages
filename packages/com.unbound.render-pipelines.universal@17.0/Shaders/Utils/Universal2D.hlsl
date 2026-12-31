#ifndef UNBOUND_URP_UNIVERSAL_2D_INCLUDED
#define UNBOUND_URP_UNIVERSAL_2D_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#if !defined(UNBOUND_URP_SURFACE_INPUT_INCLUDED)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half _Cutoff;
CBUFFER_END
#endif

struct Attributes
{
    float4 positionOS : POSITION;
    float2 uv         : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float2 uv         : TEXCOORD0;
    float4 positionCS : SV_POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

Varyings vert(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
    output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
    return output;
}

half4 frag(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    half4 albedoAlpha = SampleAlbedoAlpha(input.uv, _BaseMap, sampler_BaseMap);
    half alpha = Alpha(albedoAlpha.a, _BaseColor, _Cutoff);
    half3 color = albedoAlpha.rgb * _BaseColor.rgb;
#if defined(_SURFACE_TYPE_TRANSPARENT)
    #if defined(_ALPHAPREMULTIPLY_ON)
        color *= alpha;
    #endif
    return half4(color, alpha);
#else
    return half4(color, 1.0h);
#endif
}

#endif
