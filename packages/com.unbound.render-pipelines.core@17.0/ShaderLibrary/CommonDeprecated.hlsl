// Clean-room compatibility aliases for ShaderLibrary/CommonDeprecated.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_COMMONDEPRECATED_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_COMMONDEPRECATED_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float Linear01DepthFromNear(float depth, float4 zBufferParam)
{
    return Linear01Depth(depth, zBufferParam);
}

float3 TransformViewToProjection(float3 v)
{
    return mul((float3x3)UNITY_MATRIX_P, v);
}

#endif
