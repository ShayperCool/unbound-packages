// Clean-room UV mapping (UV0/Planar/Triplanar) helpers for ShaderLibrary/Sampling/SampleUVMapping.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_SAMPLING_SAMPLEUVMAPPING_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_SAMPLING_SAMPLEUVMAPPING_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Sampling/SampleUVMappingInternal.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Sampling/SampleUVMappingNormalInternal.hlsl"

#define UV_MAPPING_UVSET     0
#define UV_MAPPING_PLANAR    1
#define UV_MAPPING_TRIPLANAR 2

struct UVMapping
{
    int mappingType;
    float2 uv;
    float2 uvZY;
    float2 uvXZ;
    float2 uvXY;
    float3 normalWS;
    float3 triplanarWeights;
};

float4 SampleUVMapping(TEXTURE2D_PARAM(tex, smp), UVMapping uvMapping)
{
    if (uvMapping.mappingType == UV_MAPPING_TRIPLANAR)
    {
        float4 cx = SAMPLE_TEXTURE2D(tex, smp, uvMapping.uvZY);
        float4 cy = SAMPLE_TEXTURE2D(tex, smp, uvMapping.uvXZ);
        float4 cz = SAMPLE_TEXTURE2D(tex, smp, uvMapping.uvXY);
        return cx * uvMapping.triplanarWeights.x + cy * uvMapping.triplanarWeights.y + cz * uvMapping.triplanarWeights.z;
    }
    return SAMPLE_TEXTURE2D(tex, smp, uvMapping.uv);
}

#endif
