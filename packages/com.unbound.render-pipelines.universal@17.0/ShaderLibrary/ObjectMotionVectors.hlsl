// MIT License - Clean-room Unbound Universal RP Object Motion Vectors pass.
#ifndef UNBOUND_URP_OBJECT_MOTION_VECTORS_INCLUDED
#define UNBOUND_URP_OBJECT_MOTION_VECTORS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"

struct Attributes
{
    float4 positionOS    : POSITION;
    float2 uv            : TEXCOORD0;
    float3 positionOld   : TEXCOORD4;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS           : SV_POSITION;
    float4 positionCSNoJitter   : TEXCOORD0;
    float4 prevPositionCSNoJitter : TEXCOORD1;
    float2 uv                   : TEXCOORD2;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

Varyings vert(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = ApplyMotionVectorZBias(TransformWorldToHClip(posWS));
    output.positionCSNoJitter = mul(_NonJitteredViewProjMatrix, float4(posWS, 1.0));

    float3 prevPosOS = (unity_MotionVectorsParams.x > 0.0) ? input.positionOld : input.positionOS.xyz;
    float3 prevPosWS = mul(UNITY_PREV_MATRIX_M, float4(prevPosOS, 1.0)).xyz;
    output.prevPositionCSNoJitter = mul(_PrevViewProjMatrix, float4(prevPosWS, 1.0));
    #if defined(_ALPHATEST_ON)
        output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
    #else
        output.uv = input.uv;
    #endif
    return output;
}

half4 frag(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    #if defined(_ALPHATEST_ON)
        half alpha = SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, input.uv, _GlobalMipBias.x).a;
        AlphaDiscard(alpha * _BaseColor.a, _Cutoff);
    #endif
    if (unity_MotionVectorsParams.y == 0.0)
        return half4(0.0h, 0.0h, 0.0h, 1.0h);

    float2 velocity = CalcNdcMotionVectorFromCsPositions(input.positionCSNoJitter, input.prevPositionCSNoJitter);
    return EncodeMotionVector(velocity);
}

#endif
