// MIT License - Clean-room Unbound Universal RP motion vector math utilities.
#ifndef UNBOUND_URP_MOTION_VECTORS_COMMON_INCLUDED
#define UNBOUND_URP_MOTION_VECTORS_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float4 unity_MotionVectorsParams; // x: hasLastPosition, y: forceNoMotion (0 = zero velocity), z: clip-space depth bias, w: unused

float2 CalcNdcMotionVectorFromCsPositions(float4 positionCS, float4 prevPositionCS)
{
    float2 curNdc = positionCS.xy / max(abs(positionCS.w), FLT_EPS) * (positionCS.w < 0.0 ? -1.0 : 1.0);
    float2 prevNdc = prevPositionCS.xy / max(abs(prevPositionCS.w), FLT_EPS) * (prevPositionCS.w < 0.0 ? -1.0 : 1.0);
    float2 velocity = (curNdc - prevNdc) * 0.5;
#if UNITY_UV_STARTS_AT_TOP
    velocity.y = -velocity.y;
#endif
    return velocity;
}

float2 ClampMotionVector(float2 motionVector)
{
    return clamp(motionVector, float2(-1.0, -1.0), float2(1.0, 1.0));
}

float4 ApplyMotionVectorZBias(float4 positionCS)
{
#if defined(UNITY_REVERSED_Z)
    positionCS.z -= unity_MotionVectorsParams.z * positionCS.w;
#else
    positionCS.z += unity_MotionVectorsParams.z * positionCS.w;
#endif
    return positionCS;
}

half4 EncodeMotionVector(float2 motionVector)
{
    return half4((half2)motionVector, 0.0h, 1.0h);
}

float2 DecodeMotionVector(half4 encoded)
{
    return (float2)encoded.xy;
}

#endif
