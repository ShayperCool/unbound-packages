#ifndef UNBOUND_CORE_IBL_INCLUDED
#define UNBOUND_CORE_IBL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/BSDF.hlsl"

float PerceptualRoughnessToMipmapLevel(float perceptualRoughness, uint maxMipLevel)
{
    perceptualRoughness = perceptualRoughness * (1.7 - 0.7 * perceptualRoughness);
    return perceptualRoughness * float(maxMipLevel);
}

float PerceptualRoughnessToMipmapLevel(float perceptualRoughness)
{
    return PerceptualRoughnessToMipmapLevel(perceptualRoughness, UNITY_SPECCUBE_LOD_STEPS);
}

float MipmapLevelToPerceptualRoughness(float mipmapLevel)
{
    float perceptualRoughness = saturate(mipmapLevel / float(UNITY_SPECCUBE_LOD_STEPS));
    return saturate(1.7 / 1.4 - sqrt(max(2.89 / 1.96 - (2.8 / 1.96) * perceptualRoughness, 0.0)));
}

float3 GetSpecularDominantDir(float3 N, float3 R, float roughness)
{
    float smoothness = saturate(1.0 - roughness);
    float lerpFactor = smoothness * (sqrt(smoothness) + roughness);
    return SafeNormalize(lerp(N, R, lerpFactor));
}

float3 GetSpecularDominantDirArea(float3 N, float3 R, float roughness)
{
    return GetSpecularDominantDir(N, R, roughness);
}

void SampleGGXDir(float2 u, float3 V, float3x3 localToWorld, float roughness, out float3 L, out float NdotL, out float NdotH, out float VdotH)
{
    float a2 = Sq(roughness);
    float cosTheta = sqrt(saturate((1.0 - u.x) / max(1.0 + (a2 - 1.0) * u.x, FLT_MIN)));
    float sinTheta = sqrt(max(1.0 - cosTheta * cosTheta, 0.0));
    float phi = TWO_PI * u.y;
    float3 localH = float3(sinTheta * cos(phi), sinTheta * sin(phi), cosTheta);
    float3 H = SafeNormalize(mul(localH, localToWorld));
    L = reflect(-V, H);
    float3 N = localToWorld[2];
    NdotL = saturate(dot(N, L));
    NdotH = saturate(dot(N, H));
    VdotH = saturate(dot(V, H));
}

#endif
