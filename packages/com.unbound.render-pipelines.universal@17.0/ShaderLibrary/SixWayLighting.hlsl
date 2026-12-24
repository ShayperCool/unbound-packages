// MIT License - Clean-room Unbound Universal RP 6-way smoke/volumetric lighting library.
#ifndef UNBOUND_URP_SIX_WAY_LIGHTING_INCLUDED
#define UNBOUND_URP_SIX_WAY_LIGHTING_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

struct SixWaySurfaceData
{
    half3 baseColor;
    half alpha;
    half3 emission;
    half4 rightTopBack;     // r: +X (right), g: +Y (top), b: -Z (back), a: unused
    half4 leftBottomFront;  // r: -X (left), g: -Y (bottom), b: +Z (front), a: unused
    half absorptionStrength;
};

half EvaluateSixWayDirectionalFactor(half3 lightDirTS, half4 rightTopBack, half4 leftBottomFront)
{
    half3 posW = max(lightDirTS, half3(0.0h, 0.0h, 0.0h));
    half3 negW = max(-lightDirTS, half3(0.0h, 0.0h, 0.0h));
    half hMap = posW.x * rightTopBack.r + negW.x * leftBottomFront.r;
    half vMap = posW.y * rightTopBack.g + negW.y * leftBottomFront.g;
    half dMap = posW.z * leftBottomFront.b + negW.z * rightTopBack.b;
    return saturate(hMap + vMap + dMap);
}

half3 EvaluateSixWayLight(Light light, half3x3 tangentToWorld, SixWaySurfaceData s)
{
    half3 lightDirTS = (half3)SafeNormalize(mul(tangentToWorld, (float3)light.direction));
    half sixWay = EvaluateSixWayDirectionalFactor(lightDirTS, s.rightTopBack, s.leftBottomFront);
    half atten = (half)(light.distanceAttenuation * light.shadowAttenuation);
    half transmission = lerp(sixWay, pow(max(sixWay, 1e-4h), max(s.absorptionStrength, 0.1h)), saturate(s.absorptionStrength));
    return light.color * (atten * transmission);
}

half4 UniversalFragmentSixWay(InputData inputData, SixWaySurfaceData s)
{
    Light mainLight = GetMainLight(inputData.shadowCoord, inputData.positionWS, inputData.shadowMask);
    half3 lighting = EvaluateSixWayLight(mainLight, inputData.tangentToWorld, s);

#if defined(_ADDITIONAL_LIGHTS) || USE_FORWARD_PLUS
    uint lightCount = (uint)GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(lightCount)
        Light addLight = GetAdditionalLight(lightIndex, inputData.positionWS, inputData.shadowMask);
        lighting += EvaluateSixWayLight(addLight, inputData.tangentToWorld, s);
    LIGHT_LOOP_END
#endif

    half3 ambient = SampleSH((half3)inputData.normalWS);
    half3 color = s.baseColor * (lighting + ambient) + s.emission;
    return half4(color, s.alpha);
}

#endif
