// Clean-room internal planar/triplanar UV sampling helpers.
#ifndef UNBOUND_CORE_SHADERLIBRARY_SAMPLING_SAMPLEUVMAPPINGINTERNAL_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_SAMPLING_SAMPLEUVMAPPINGINTERNAL_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float3 ComputeTriplanarWeights(float3 normalWS, float sharpness)
{
    float3 w = pow(abs(normalWS), max(sharpness, 1.0));
    return w / max(w.x + w.y + w.z, FLT_EPS);
}

float4 SampleTexture2DTriplanar(TEXTURE2D_PARAM(tex, smp), float3 posWS, float3 normalWS, float tileScale, float sharpness)
{
    float3 w = ComputeTriplanarWeights(normalWS, sharpness);
    float4 cx = SAMPLE_TEXTURE2D(tex, smp, posWS.zy * tileScale);
    float4 cy = SAMPLE_TEXTURE2D(tex, smp, posWS.xz * tileScale);
    float4 cz = SAMPLE_TEXTURE2D(tex, smp, posWS.xy * tileScale);
    return cx * w.x + cy * w.y + cz * w.z;
}

#endif
