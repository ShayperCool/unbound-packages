#ifndef BUILTIN_DECLARE_NORMALS_TEXTURE_INCLUDED
#define BUILTIN_DECLARE_NORMALS_TEXTURE_INCLUDED

TEXTURE2D(_CameraDepthNormalsTexture);
SAMPLER(sampler_CameraDepthNormalsTexture);

float3 SampleSceneNormals(float2 uv)
{
    float4 enc = SAMPLE_TEXTURE2D(_CameraDepthNormalsTexture, sampler_CameraDepthNormalsTexture, uv);
    return normalize(enc.xyz * 2.0f - 1.0f);
}

#endif // BUILTIN_DECLARE_NORMALS_TEXTURE_INCLUDED
