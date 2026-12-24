// MIT License - Clean-room Unbound Universal RP ShaderGraph Six-Way Forward pass.
#ifndef UNBOUND_URP_SG_SIX_WAY_FORWARD_PASS_INCLUDED
#define UNBOUND_URP_SG_SIX_WAY_FORWARD_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SixWayLighting.hlsl"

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

    SixWaySurfaceData sixWay;
    sixWay.baseColor = sd.BaseColor;
    sixWay.alpha = sd.Alpha;
    sixWay.emission = sd.Emission;
    sixWay.rightTopBack = half4(0.5h, 0.5h, 0.5h, 1.0h);
    sixWay.leftBottomFront = half4(0.5h, 0.5h, 0.5h, 1.0h);
    sixWay.absorptionStrength = 1.0h;

#if defined(VARYINGS_NEED_POSITION_WS)
    float3 posWS = unpacked.positionWS;
#else
    float3 posWS = float3(0.0, 0.0, 0.0);
#endif
#if defined(VARYINGS_NEED_NORMAL_WS)
    half3 nWS = (half3)SafeNormalize(unpacked.normalWS);
#else
    half3 nWS = half3(0.0h, 1.0h, 0.0h);
#endif

    InputData inputData;
    ZERO_INITIALIZE(InputData, inputData);
    inputData.positionWS = posWS;
    inputData.positionCS = unpacked.positionCS;
    inputData.normalWS = nWS;
    inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(posWS);
    inputData.shadowCoord = TransformWorldToShadowCoord(posWS);
    inputData.bakedGI = SampleSH(nWS);
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(unpacked.positionCS);
    inputData.shadowMask = half4(1.0h, 1.0h, 1.0h, 1.0h);
    inputData.tangentToWorld = half3x3(half3(1, 0, 0), half3(0, 1, 0), nWS);

    half4 color = UniversalFragmentSixWay(inputData, sixWay);
    float viewDist = max(0.0, -TransformWorldToView(posWS).z);
    color.rgb = MixFog(color.rgb, (half)ComputeFogFactorZ0ToFar(viewDist));
    return color;
}

#endif
