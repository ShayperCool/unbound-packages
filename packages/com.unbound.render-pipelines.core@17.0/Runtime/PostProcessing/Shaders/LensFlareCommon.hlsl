// Clean-room data-driven lens flare shader helpers for Runtime/PostProcessing/Shaders/LensFlareCommon.hlsl.
#ifndef UNBOUND_CORE_RUNTIME_POSTPROCESSING_SHADERS_LENSFLARECOMMON_HLSL_INCLUDED
#define UNBOUND_CORE_RUNTIME_POSTPROCESSING_SHADERS_LENSFLARECOMMON_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/UnityInstancing.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/TextureXR.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"

TEXTURE2D(_FlareTex);
SAMPLER(sampler_FlareTex);
TEXTURE2D_X(_FlareOcclusionTex);

float4 _FlareColorValue;
float4 _FlareData0;
float4 _FlareData1;
float4 _FlareData2;
float4 _FlareData3;
float4 _FlareData4;
float4 _FlareData5;

struct LensFlareVaryings
{
    float4 positionCS : SV_POSITION;
    float2 texcoord : TEXCOORD0;
    float4 color : COLOR0;
    UNITY_VERTEX_OUTPUT_STEREO
};

float4 ComputeLensFlareColor(float2 uv, float4 tint)
{
    float2 centered = uv * 2.0 - 1.0;
    float r = length(centered);
    float falloff = saturate(1.0 - r);
    float4 texCol = SAMPLE_TEXTURE2D(_FlareTex, sampler_FlareTex, uv);
    float mask = max(texCol.a, falloff * falloff);
    return float4(tint.rgb * texCol.rgb * mask, tint.a * mask);
}

#endif
