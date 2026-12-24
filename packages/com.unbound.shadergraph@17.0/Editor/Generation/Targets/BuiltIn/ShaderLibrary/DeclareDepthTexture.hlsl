#ifndef BUILTIN_DECLARE_DEPTH_TEXTURE_INCLUDED
#define BUILTIN_DECLARE_DEPTH_TEXTURE_INCLUDED

TEXTURE2D(_CameraDepthTexture);
SAMPLER(sampler_CameraDepthTexture);

float SampleSceneDepth(float2 uv)
{
    return SAMPLE_TEXTURE2D(_CameraDepthTexture, sampler_CameraDepthTexture, uv).r;
}

#endif // BUILTIN_DECLARE_DEPTH_TEXTURE_INCLUDED
