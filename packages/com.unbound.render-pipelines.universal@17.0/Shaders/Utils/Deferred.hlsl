// MIT License - Clean-room Unbound Universal RP Deferred shading common utilities.
#ifndef UNBOUND_URP_DEFERRED_UTILS_INCLUDED
#define UNBOUND_URP_DEFERRED_UTILS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityGBuffer.hlsl"

TEXTURE2D(_GBuffer0); SAMPLER(sampler_GBuffer0);
TEXTURE2D(_GBuffer1); SAMPLER(sampler_GBuffer1);
TEXTURE2D(_GBuffer2); SAMPLER(sampler_GBuffer2);
TEXTURE2D(_GBuffer3); SAMPLER(sampler_GBuffer3);
TEXTURE2D(_DeferredDepthTexture); SAMPLER(sampler_DeferredDepthTexture);

float4x4 _DeferredInvVP;
float _DeferredReversedZ;

half3 UnpackDeferredNormalWS(half3 packedNormal)
{
    return (half3)SafeNormalize((float3)UrpDecodeCameraNormal(packedNormal));
}

float3 ReconstructDeferredPositionWS(float2 uv, float rawDepth)
{
    float2 ndcXY = uv * 2.0 - 1.0;
    float ndcZ = (_DeferredReversedZ > 0.5) ? ((1.0 - rawDepth) * 2.0 - 1.0) : (rawDepth * 2.0 - 1.0);
    float4 posH = mul(_DeferredInvVP, float4(ndcXY, ndcZ, 1.0));
    return posH.xyz / max(abs(posH.w), 1e-6) * (posH.w < 0.0 ? -1.0 : 1.0);
}

half ComputeDeferredResidualSSAO(half materialOcclusion, float2 uv)
{
    AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(uv);
    half effectiveOcc = min(materialOcclusion, aoFactor.indirectAmbientOcclusion);
    return (materialOcclusion > 1e-4h) ? saturate(effectiveOcc / materialOcclusion) : aoFactor.indirectAmbientOcclusion;
}

#endif
