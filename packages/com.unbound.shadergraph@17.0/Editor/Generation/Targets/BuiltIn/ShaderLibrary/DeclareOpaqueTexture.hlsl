#ifndef BUILTIN_DECLARE_OPAQUE_TEXTURE_INCLUDED
#define BUILTIN_DECLARE_OPAQUE_TEXTURE_INCLUDED

TEXTURE2D(_CameraOpaqueTexture);
SAMPLER(sampler_CameraOpaqueTexture);

float3 SampleSceneColor(float2 uv)
{
    return SAMPLE_TEXTURE2D(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, uv).rgb;
}

#endif // BUILTIN_DECLARE_OPAQUE_TEXTURE_INCLUDED
