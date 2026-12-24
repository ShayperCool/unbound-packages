#ifndef UNBOUND_CORE_COMMON_MATERIAL_INCLUDED
#define UNBOUND_CORE_COMMON_MATERIAL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

#define DEFAULT_SPECULAR_VALUE 0.04
#define kDielectricSpec float4(0.04, 0.04, 0.04, 1.0 - 0.04)
#define CLEAR_COAT_IOR  1.5
#define CLEAR_COAT_IETA (1.0 / CLEAR_COAT_IOR)

float3 ConvertF0ForAirInterfaceToF0ForClearCoat15Fast(float3 f0)
{
    return saturate(f0 * (f0 * (0.941892 - 0.263008 * f0) + 0.346479) - 0.0285998);
}

float RoughnessToVariance(float roughness)
{
    float r2 = roughness * roughness;
    return r2 / max(2.0 * (1.0 - r2), FLT_EPS);
}

float VarianceToRoughness(float variance)
{
    return sqrt(saturate((2.0 * variance) / (1.0 + 2.0 * variance)));
}

float PerceptualSmoothnessToPerceptualRoughness(float perceptualSmoothness)
{
    return (1.0 - perceptualSmoothness);
}

float PerceptualRoughnessToPerceptualSmoothness(float perceptualRoughness)
{
    return (1.0 - perceptualRoughness);
}

float PerceptualRoughnessToRoughness(float perceptualRoughness)
{
    return perceptualRoughness * perceptualRoughness;
}

float RoughnessToPerceptualRoughness(float roughness)
{
    return sqrt(max(roughness, 0.0));
}

float SmoothnessToRoughness(float smoothness)
{
    return PerceptualRoughnessToRoughness(PerceptualSmoothnessToPerceptualRoughness(smoothness));
}

float RoughnessToSmoothness(float roughness)
{
    return PerceptualRoughnessToPerceptualSmoothness(RoughnessToPerceptualRoughness(roughness));
}

float ComputeMicroShadowing(float ao, float NdotL, float opacity)
{
    float aperture = 2.0 * ao * ao;
    float microshadow = saturate(abs(NdotL) + aperture - 1.0);
    return lerp(1.0, microshadow, opacity);
}

float3 BlendNormalRNM(float3 n1, float3 n2)
{
    float3 t = n1.xyz + float3(0.0, 0.0, 1.0);
    float3 u = n2.xyz * float3(-1.0, -1.0, 1.0);
    float3 r = (t / max(t.z, FLT_EPS)) * dot(t, u) - u;
    return SafeNormalize(r);
}

float3 BlendNormal(float3 n1, float3 n2)
{
    return SafeNormalize(float3(n1.xy + n2.xy, n1.z * n2.z));
}

float3 GetDetailNormal(float3 normalTS, float3 detailNormalTS, float detailMask)
{
    return BlendNormalRNM(normalTS, lerp(float3(0.0, 0.0, 1.0), detailNormalTS, detailMask));
}

#endif
