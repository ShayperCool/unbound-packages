// MIT License - Clean-room Unbound Universal RP Scalable Ambient Obscurance (McGuire SAO) library.
#ifndef UNBOUND_URP_SSAO_INCLUDED
#define UNBOUND_URP_SSAO_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/AmbientOcclusion.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

TEXTURE2D(_SSAODepthTexture); SAMPLER(sampler_SSAODepthTexture);
float4 _SSAOParams;          // x: intensity, y: radius, z: falloff, w: reversedZ
float4 _SSAOCameraParams;    // x: near, y: far, z: isOrtho, w: tanHalfFovY
float4 _SSAOProjParams;      // x: tanHalfFovX, y: tanHalfFovY, z: useNormals, w: signed (-1), remapped (0) or oct (1)
float4 _SSAOTexelSize;       // xy: 1/w, 1/h, zw: w, h
float4 _SSAODepthTexelSize;  // xy: 1/dw, 1/dh, zw: dw, dh
float4x4 _SSAOViewMatrix;

float SampleSSAOLinearDepth(float2 uv)
{
    float d = SAMPLE_TEXTURE2D(_SSAODepthTexture, sampler_SSAODepthTexture, uv).r;
    if (_SSAOParams.w > 0.5)
        d = 1.0 - d;
    float nearP = max(_SSAOCameraParams.x, 0.01);
    float farP = max(_SSAOCameraParams.y, nearP + 0.1);
    if (_SSAOCameraParams.z > 0.5)
        return lerp(nearP, farP, d);
    return (nearP * farP) / max(farP - d * (farP - nearP), 0.0001);
}

float3 ReconstructSSAOViewPos(float2 uv, float linearDepth)
{
    float2 ndc = uv * 2.0 - 1.0;
    if (_SSAOCameraParams.z > 0.5)
        return float3(ndc.x * _SSAOProjParams.x, ndc.y * _SSAOProjParams.y, -linearDepth);
    return float3(ndc.x * _SSAOProjParams.x * linearDepth, ndc.y * _SSAOProjParams.y * linearDepth, -linearDepth);
}

float3 DecodeSSAONormalWS(float2 uv)
{
    float3 packedN = SAMPLE_TEXTURE2D(_CameraNormalsTexture, sampler_CameraNormalsTexture, uv).rgb;
    if (_SSAOProjParams.w > 0.5)
        return UrpDecodeOctNormal(packedN.xy);
    return SafeNormalize(_SSAOProjParams.w == 0.0 ? packedN * 2.0 - 1.0 : packedN);
}

float ComputeSSAOBilateralWeight(float centerDepth, float3 centerNormal, float2 tapUV)
{
    float tapDepth = SampleSSAOLinearDepth(tapUV);
    float depthTol = max(centerDepth * 0.05, 0.025);
    float wDepth = saturate(1.0 - abs(centerDepth - tapDepth) / depthTol);
    if (_SSAOProjParams.z > 0.5)
    {
        float3 tapNormal = DecodeSSAONormalWS(tapUV);
        float ndot = saturate(dot(centerNormal, tapNormal));
        float wNorm = ndot * ndot;
        return wDepth * (wNorm * wNorm);
    }
    return wDepth;
}

half EvaluateSSAOOcclusion(float2 uv)
{
    float centerDepth = SampleSSAOLinearDepth(uv);
    float farP = max(_SSAOCameraParams.y, max(_SSAOCameraParams.x, 0.01) + 0.1);
    if (centerDepth >= farP * 0.999)
        return 1.0h;

    float3 centerPosVS = ReconstructSSAOViewPos(uv, centerDepth);
    float3 normalWS = DecodeSSAONormalWS(uv);
    float3 normalVS = SafeNormalize(mul((float3x3)_SSAOViewMatrix, normalWS));

    float radius = max(_SSAOParams.y, 0.05);
    float radiusSq = radius * radius;
    float bias = max(0.01 * centerDepth, 0.005);
    float2 screenRadius = (_SSAOCameraParams.z > 0.5)
        ? (radius / max(_SSAOProjParams.xy, float2(0.01, 0.01))) * 0.5
        : (radius / max(centerDepth * _SSAOProjParams.xy, float2(0.01, 0.01))) * 0.5;
    screenRadius = clamp(screenRadius, _SSAOTexelSize.xy, float2(0.15, 0.15));

    float sum = 0.0;
    const int kSamples = 8;
    float baseAngle = frac(sin(dot(uv * _SSAOTexelSize.zw, float2(12.9898, 78.233))) * 43758.5453) * TWO_PI;
    for (int i = 0; i < kSamples; ++i)
    {
        float alpha = ((float)i + 0.5) / (float)kSamples;
        float angle = baseAngle + alpha * TWO_PI * 3.0;
        float2 offset = float2(cos(angle), sin(angle)) * (alpha * screenRadius);
        float2 tapUV = saturate(uv + offset);
        float tapDepth = SampleSSAOLinearDepth(tapUV);
        float3 v = ReconstructSSAOViewPos(tapUV, tapDepth) - centerPosVS;
        float vv = dot(v, v);
        float vn = dot(v, normalVS) - bias;
        float f = max(radiusSq - vv, 0.0);
        sum += (f * f * f) * max(vn / (vv + 0.01), 0.0);
    }
    float invR5 = rcp(max(radiusSq * radiusSq * radius * (float)kSamples, 1e-12));
    float ao = saturate(1.0 - sum * invR5 * _SSAOParams.x * 2.0);
    if (_SSAOParams.z > 0.0)
        ao = lerp(ao, 1.0, saturate(centerDepth / _SSAOParams.z));
    return (half)ao;
}

#endif
