// MIT License - Clean-room Unbound Universal RP ShaderGraph Unlit GBuffer pass.
#ifndef UNBOUND_URP_SG_UNLIT_GBUFFER_PASS_INCLUDED
#define UNBOUND_URP_SG_UNLIT_GBUFFER_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityGBuffer.hlsl"

PackedVaryings vert(Attributes input)
{
    Varyings output = BuildVaryings(input);
    return PackVaryings(output);
}

FragmentOutput frag(PackedVaryings packedInput)
{
    Varyings unpacked = UnpackVaryings(packedInput);
    UNITY_SETUP_INSTANCE_ID(unpacked);

    SurfaceDescription sd = BuildSurfaceDescription(unpacked);
#if defined(_ALPHATEST_ON)
    clip(sd.Alpha - sd.AlphaClipThreshold);
#endif

#if defined(VARYINGS_NEED_NORMAL_WS)
    half3 nWS = (half3)SafeNormalize(unpacked.normalWS);
#else
    half3 nWS = half3(0.0h, 1.0h, 0.0h);
#endif

    FragmentOutput output;
    output.GBuffer0 = half4(0.0h, 0.0h, 0.0h, URP_SPECULAR_HIGHLIGHTS_OFF_BIT / 255.0h);
    output.GBuffer1 = half4(0.0h, 0.0h, 0.0h, 1.0h);
    output.GBuffer2 = half4(UrpPackGBufferNormal(nWS), 0.0h);
    output.GBuffer3 = half4(sd.BaseColor, 1.0h);
    return output;
}

#endif
