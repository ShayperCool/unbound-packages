#ifndef UNBOUND_URP_DECLARE_NORMALS_TEXTURE_INCLUDED
#define UNBOUND_URP_DECLARE_NORMALS_TEXTURE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE2D(_CameraNormalsTexture);
SAMPLER(sampler_CameraNormalsTexture);

float3 SampleSceneNormals(float2 uv)
{
    return UrpDecodeCameraNormal(SAMPLE_TEXTURE2D(_CameraNormalsTexture, sampler_CameraNormalsTexture, uv).xyz);
}

float3 LoadSceneNormals(uint2 uv)
{
    return UrpDecodeCameraNormal(LOAD_TEXTURE2D(_CameraNormalsTexture, uv).xyz);
}

#endif
