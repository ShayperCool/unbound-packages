// MIT License - Clean-room Unbound Universal RP ShaderGraph Motion Vector pass.
#ifndef UNBOUND_URP_SG_MOTION_VECTOR_PASS_INCLUDED
#define UNBOUND_URP_SG_MOTION_VECTOR_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"

PackedVaryings vert(Attributes input)
{
    Varyings output = BuildVaryings(input);
    return PackVaryings(output);
}

half4 frag(PackedVaryings packedInput) : SV_Target
{
    Varyings unpacked = UnpackVaryings(packedInput);
    UNITY_SETUP_INSTANCE_ID(unpacked);

    SurfaceDescription sd = BuildSurfaceDescription(unpacked);
#if defined(_ALPHATEST_ON)
    clip(sd.Alpha - sd.AlphaClipThreshold);
#endif

#if defined(VARYINGS_NEED_POSITION_WS)
    float4 curCS = mul(_NonJitteredViewProjMatrix, float4(unpacked.positionWS, 1.0));
    float4 prevCS = mul(_PrevViewProjMatrix, float4(unpacked.positionWS, 1.0));
    float2 mv = CalcNdcMotionVectorFromCsPositions(curCS, prevCS);
    return EncodeMotionVector(mv);
#else
    return half4(0.0h, 0.0h, 0.0h, 1.0h);
#endif
}

#endif
