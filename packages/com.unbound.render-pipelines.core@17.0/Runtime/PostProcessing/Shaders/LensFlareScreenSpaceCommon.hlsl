// Clean-room screen-space lens flare shader helpers for Runtime/PostProcessing/Shaders/LensFlareScreenSpaceCommon.hlsl.
#ifndef UNBOUND_CORE_RUNTIME_POSTPROCESSING_SHADERS_LENSFLARESCREENSPACECOMMON_HLSL_INCLUDED
#define UNBOUND_CORE_RUNTIME_POSTPROCESSING_SHADERS_LENSFLARESCREENSPACECOMMON_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

TEXTURE2D_X(_LensFlareScreenSpaceBloomMipTexture);
TEXTURE2D_X(_LensFlareScreenSpaceStreakTex);
TEXTURE2D_X(_LensFlareScreenSpaceMip1);
TEXTURE2D_X(_LensFlareScreenSpaceResultTexture);

float4 _LensFlareScreenSpaceParams1;
float4 _LensFlareScreenSpaceParams2;
float4 _LensFlareScreenSpaceParams3;
float4 _LensFlareScreenSpaceParams4;
float4 _LensFlareScreenSpaceParams5;
float4 _LensFlareScreenSpaceTintColor;

float4 FragmentPrefilter(Varyings input) : SV_Target
{
    float2 mirroredUV = float2(1.0, 1.0) - input.texcoord;
    float3 col = SAMPLE_TEXTURE2D_X_LOD(_LensFlareScreenSpaceBloomMipTexture, sampler_LinearClamp, mirroredUV, 0.0).rgb;
    float intensity = max(_LensFlareScreenSpaceParams1.x, 0.0);
    return float4(col * intensity * _LensFlareScreenSpaceTintColor.rgb, 1.0);
}

float4 FragmentDownsample(Varyings input) : SV_Target
{
    float2 texel = _BlitTexture_TexelSize.xy;
    float3 sum = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, input.texcoord + float2(-texel.x, -texel.y), 0.0).rgb
               + SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, input.texcoord + float2( texel.x, -texel.y), 0.0).rgb
               + SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, input.texcoord + float2(-texel.x,  texel.y), 0.0).rgb
               + SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, input.texcoord + float2( texel.x,  texel.y), 0.0).rgb;
    return float4(sum * 0.25, 1.0);
}

float4 FragmentUpsample(Varyings input) : SV_Target
{
    float3 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, input.texcoord, 0.0).rgb;
    return float4(c, 1.0);
}

float4 FragmentComposition(Varyings input) : SV_Target
{
    float3 baseCol = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, input.texcoord, 0.0).rgb;
    float3 streakCol = SAMPLE_TEXTURE2D_X_LOD(_LensFlareScreenSpaceStreakTex, sampler_LinearClamp, input.texcoord, 0.0).rgb;
    return float4(baseCol + streakCol, 1.0);
}

float4 FragmentWriteToBloomTexture(Varyings input) : SV_Target
{
    return SAMPLE_TEXTURE2D_X_LOD(_LensFlareScreenSpaceResultTexture, sampler_LinearClamp, input.texcoord, 0.0);
}

#endif
