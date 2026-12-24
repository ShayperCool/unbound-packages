// MIT License - Clean-room Unbound Universal RP Camera Rendering Layers texture accessors.
#ifndef UNBOUND_URP_DECLARE_RENDERING_LAYER_TEXTURE_INCLUDED
#define UNBOUND_URP_DECLARE_RENDERING_LAYER_TEXTURE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE2D(_CameraRenderingLayersTexture);
SAMPLER(sampler_CameraRenderingLayersTexture);

uint DecodeCameraRenderingLayer(float4 encoded)
{
    uint mask = (uint)round(saturate(encoded.r) * 255.0);
    return mask == 0u ? 1u : mask;
}

uint SampleSceneRenderingLayer(float2 uv)
{
    float4 encoded = SAMPLE_TEXTURE2D(_CameraRenderingLayersTexture, sampler_CameraRenderingLayersTexture, uv);
    return DecodeCameraRenderingLayer(encoded);
}

uint LoadSceneRenderingLayer(uint2 positionSS)
{
    float4 encoded = LOAD_TEXTURE2D(_CameraRenderingLayersTexture, positionSS);
    return DecodeCameraRenderingLayer(encoded);
}

#endif
