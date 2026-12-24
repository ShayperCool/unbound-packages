// Clean-room internal triplanar normal map sampling helpers.
#ifndef UNBOUND_CORE_SHADERLIBRARY_SAMPLING_SAMPLEUVMAPPINGNORMALINTERNAL_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_SAMPLING_SAMPLEUVMAPPINGNORMALINTERNAL_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Sampling/SampleUVMappingInternal.hlsl"

float3 SampleNormalTriplanar(TEXTURE2D_PARAM(tex, smp), float3 posWS, float3 normalWS, float tileScale, float scale, float sharpness)
{
    float3 w = ComputeTriplanarWeights(normalWS, sharpness);
    float3 nx = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, smp, posWS.zy * tileScale), scale);
    float3 ny = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, smp, posWS.xz * tileScale), scale);
    float3 nz = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, smp, posWS.xy * tileScale), scale);
    float3 worldX = float3(nx.z * sign(normalWS.x), nx.y, nx.x);
    float3 worldY = float3(ny.x, ny.z * sign(normalWS.y), ny.y);
    float3 worldZ = float3(nz.x, nz.y, nz.z * sign(normalWS.z));
    return SafeNormalize(worldX * w.x + worldY * w.y + worldZ * w.z);
}

#endif
