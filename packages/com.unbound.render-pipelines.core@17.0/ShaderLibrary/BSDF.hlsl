#ifndef UNBOUND_CORE_BSDF_INCLUDED
#define UNBOUND_CORE_BSDF_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"

float F_Schlick(float f0, float f90, float u)
{
    float x = 1.0 - u;
    float x2 = x * x;
    float x5 = x2 * x2 * x;
    return f0 + (f90 - f0) * x5;
}

float3 F_Schlick(float3 f0, float f90, float u)
{
    float x = 1.0 - u;
    float x2 = x * x;
    float x5 = x2 * x2 * x;
    return f0 + (f90 - f0) * x5;
}

float3 F_Schlick(float3 f0, float u)
{
    return F_Schlick(f0, 1.0, u);
}

float F_Schlick(float f0, float u)
{
    return F_Schlick(f0, 1.0, u);
}

float D_GGXNoPI(float NdotH, float roughness)
{
    float a2 = Sq(roughness);
    float s = (NdotH * a2 - NdotH) * NdotH + 1.0;
    return a2 / max(s * s, FLT_MIN);
}

float D_GGX(float NdotH, float roughness)
{
    return INV_PI * D_GGXNoPI(NdotH, roughness);
}

float V_SmithJointGGX(float NdotL, float NdotV, float roughness)
{
    float a2 = Sq(roughness);
    float lambdaV = NdotL * sqrt((-NdotV * a2 + NdotV) * NdotV + a2);
    float lambdaL = NdotV * sqrt((-NdotL * a2 + NdotL) * NdotL + a2);
    return 0.5 / max(lambdaV + lambdaL, FLT_MIN);
}

float V_SmithJointGGXApprox(float NdotL, float NdotV, float roughness)
{
    float a = roughness;
    float lambdaV = NdotL * (NdotV * (1.0 - a) + a);
    float lambdaL = NdotV * (NdotL * (1.0 - a) + a);
    return 0.5 / max(lambdaV + lambdaL, FLT_MIN);
}

float DV_SmithJointGGX(float NdotH, float NdotL, float NdotV, float roughness)
{
    return D_GGX(NdotH, roughness) * V_SmithJointGGX(NdotL, NdotV, roughness);
}

float D_GGXAnisotropic(float TdotH, float BdotH, float NdotH, float roughnessT, float roughnessB)
{
    float f = Sq(TdotH / max(roughnessT, FLT_EPS)) + Sq(BdotH / max(roughnessB, FLT_EPS)) + Sq(NdotH);
    return 1.0 / max(PI * roughnessT * roughnessB * f * f, FLT_MIN);
}

float V_SmithJointGGXAnisotropic(float TdotV, float BdotV, float NdotV, float TdotL, float BdotL, float NdotL, float roughnessT, float roughnessB)
{
    float lambdaV = NdotL * length(float3(roughnessT * TdotV, roughnessB * BdotV, NdotV));
    float lambdaL = NdotV * length(float3(roughnessT * TdotL, roughnessB * BdotL, NdotL));
    return 0.5 / max(lambdaV + lambdaL, FLT_MIN);
}

float Lambert() { return INV_PI; }

float DisneyDiffuse(float NdotV, float NdotL, float LdotV, float perceptualRoughness)
{
    // LdotH^2 = (1 + LdotV) / 2
    float LdotH2 = saturate(0.5 + 0.5 * LdotV);
    float fd90 = 0.5 + 2.0 * perceptualRoughness * LdotH2;
    float lightScatter = F_Schlick(1.0, fd90, NdotL);
    float viewScatter  = F_Schlick(1.0, fd90, NdotV);
    return lightScatter * viewScatter * INV_PI;
}

float BurleyDiffuse(float NdotV, float NdotL, float LdotH, float perceptualRoughness)
{
    float fd90 = 0.5 + 2.0 * LdotH * LdotH * perceptualRoughness;
    float lightScatter = F_Schlick(1.0, fd90, NdotL);
    float viewScatter  = F_Schlick(1.0, fd90, NdotV);
    return lightScatter * viewScatter * INV_PI;
}

void ConvertAnisotropyToRoughness(float perceptualRoughness, float anisotropy, out float roughnessT, out float roughnessB)
{
    float r = PerceptualRoughnessToRoughness(perceptualRoughness);
    roughnessT = max(r * (1.0 + anisotropy), 0.001);
    roughnessB = max(r * (1.0 - anisotropy), 0.001);
}

float3 GetDiffuseOrDefaultColor(float3 baseColor, float metallic)
{
    return baseColor * (1.0 - metallic);
}

float3 ComputeFresnel0(float3 baseColor, float metallic, float3 dielectricF0)
{
    return lerp(dielectricF0, baseColor, metallic);
}

#endif
