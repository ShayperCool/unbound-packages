#ifndef UNBOUND_URP_DECLARE_DEPTH_TEXTURE_INCLUDED
#define UNBOUND_URP_DECLARE_DEPTH_TEXTURE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE2D(_CameraDepthTexture);
SAMPLER(sampler_CameraDepthTexture);

float SampleSceneDepth(float2 uv)
{
    return SAMPLE_TEXTURE2D(_CameraDepthTexture, sampler_CameraDepthTexture, uv).r;
}

float LoadSceneDepth(uint2 uv)
{
    return LOAD_TEXTURE2D(_CameraDepthTexture, uv).r;
}

#endif
