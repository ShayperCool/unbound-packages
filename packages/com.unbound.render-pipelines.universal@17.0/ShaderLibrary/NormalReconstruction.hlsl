// MIT License - Clean-room Unbound Universal RP depth-buffer normal reconstruction.
#ifndef UNBOUND_URP_NORMAL_RECONSTRUCTION_INCLUDED
#define UNBOUND_URP_NORMAL_RECONSTRUCTION_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

float3 ReconstructViewPositionFromDepth(float2 uv, float rawDepth)
{
    float3 posWS = ComputeWorldSpacePosition(uv, rawDepth, UNITY_MATRIX_I_VP);
    return TransformWorldToView(posWS);
}

half3 ReconstructNormalFromDepthLow(float2 uv)
{
    float dC = SampleSceneDepth(uv);
    float3 pC = ComputeWorldSpacePosition(uv, dC, UNITY_MATRIX_I_VP);
    float3 dpdx = ddx(pC);
    float3 dpdy = ddy(pC);
    return (half3)SafeNormalize(cross(dpdy, dpdx));
}

half3 ReconstructNormalFromDepthMedium(float2 uv, float2 texelSize)
{
    float dC = SampleSceneDepth(uv);
    float dR = SampleSceneDepth(uv + float2(texelSize.x, 0.0));
    float dU = SampleSceneDepth(uv + float2(0.0, texelSize.y));

    float3 pC = ComputeWorldSpacePosition(uv, dC, UNITY_MATRIX_I_VP);
    float3 pR = ComputeWorldSpacePosition(uv + float2(texelSize.x, 0.0), dR, UNITY_MATRIX_I_VP);
    float3 pU = ComputeWorldSpacePosition(uv + float2(0.0, texelSize.y), dU, UNITY_MATRIX_I_VP);
    return (half3)SafeNormalize(cross(pU - pC, pR - pC));
}

half3 ReconstructNormalFromDepthHigh(float2 uv, float2 texelSize)
{
    float dC = SampleSceneDepth(uv);
    float dL = SampleSceneDepth(uv - float2(texelSize.x, 0.0));
    float dR = SampleSceneDepth(uv + float2(texelSize.x, 0.0));
    float dD = SampleSceneDepth(uv - float2(0.0, texelSize.y));
    float dU = SampleSceneDepth(uv + float2(0.0, texelSize.y));

    float3 pC = ComputeWorldSpacePosition(uv, dC, UNITY_MATRIX_I_VP);
    float3 dx = (abs(dL - dC) < abs(dR - dC))
        ? (pC - ComputeWorldSpacePosition(uv - float2(texelSize.x, 0.0), dL, UNITY_MATRIX_I_VP))
        : (ComputeWorldSpacePosition(uv + float2(texelSize.x, 0.0), dR, UNITY_MATRIX_I_VP) - pC);
    float3 dy = (abs(dD - dC) < abs(dU - dC))
        ? (pC - ComputeWorldSpacePosition(uv - float2(0.0, texelSize.y), dD, UNITY_MATRIX_I_VP))
        : (ComputeWorldSpacePosition(uv + float2(0.0, texelSize.y), dU, UNITY_MATRIX_I_VP) - pC);
    return (half3)SafeNormalize(cross(dy, dx));
}

#endif
