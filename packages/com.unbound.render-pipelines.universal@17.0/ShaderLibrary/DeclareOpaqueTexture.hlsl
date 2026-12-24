#ifndef UNBOUND_URP_DECLARE_OPAQUE_TEXTURE_INCLUDED
#define UNBOUND_URP_DECLARE_OPAQUE_TEXTURE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE2D(_CameraOpaqueTexture);
SAMPLER(sampler_CameraOpaqueTexture);

half3 SampleSceneColor(float2 uv)
{
    return SAMPLE_TEXTURE2D(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, uv).rgb;
}

half3 LoadSceneColor(uint2 uv)
{
    return LOAD_TEXTURE2D(_CameraOpaqueTexture, uv).rgb;
}

#endif
