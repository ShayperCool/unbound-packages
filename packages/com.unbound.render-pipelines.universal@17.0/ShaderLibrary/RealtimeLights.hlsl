#ifndef UNBOUND_URP_REALTIME_LIGHTS_INCLUDED
#define UNBOUND_URP_REALTIME_LIGHTS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

struct Light
{
    half3 direction;
    half3 color;
    float distanceAttenuation;
    half shadowAttenuation;
    uint layerMask;
};

#if USE_FORWARD_PLUS
    #define LIGHT_LOOP_BEGIN(lightCount) { \
        uint _fpLightCount = min((uint)_AdditionalLightsCount.y, (uint)MAX_VISIBLE_LIGHTS); \
        for (uint lightIndex = 0u; lightIndex < _fpLightCount; ++lightIndex) {
    #define LIGHT_LOOP_END } }
#else
    #define LIGHT_LOOP_BEGIN(lightCount) \
        for (uint lightIndex = 0u; lightIndex < (uint)(lightCount); ++lightIndex) {
    #define LIGHT_LOOP_END }
#endif

Light GetMainLight()
{
    Light light;
    light.direction = (half3)_MainLightPosition.xyz;
    #if USE_FORWARD_PLUS
        #if defined(LIGHTMAP_ON) && defined(LIGHTMAP_SHADOW_MIXING)
            light.distanceAttenuation = _MainLightColor.a;
        #else
            light.distanceAttenuation = 1.0;
        #endif
    #else
        light.distanceAttenuation = unity_LightData.z;
    #endif
    light.shadowAttenuation = 1.0h;
    light.color = _MainLightColor.rgb;
    light.layerMask = _MainLightLayerMask;
    return light;
}

Light GetMainLight(float4 shadowCoord)
{
    Light light = GetMainLight();
    light.shadowAttenuation = MainLightRealtimeShadow(shadowCoord);
    return light;
}

Light GetMainLight(float4 shadowCoord, float3 positionWS, half4 shadowMask)
{
    Light light = GetMainLight();
    light.shadowAttenuation = MainLightShadow(shadowCoord, positionWS, shadowMask, _MainLightOcclusionProbesChannel);
    return light;
}

int GetAdditionalLightsCount()
{
#if USE_FORWARD_PLUS
    return 0;
#else
    return int(min(_AdditionalLightsCount.x, unity_LightData.y));
#endif
}

int GetPerObjectLightIndex(uint index)
{
#if USE_STRUCTURED_BUFFER_FOR_LIGHT_DATA
    return _AdditionalLightsIndices[uint(unity_LightData.x) + index];
#else
    uint clampedIdx = min(index, 7u);
    float4 tmp = unity_LightIndices[clampedIdx / 4u];
    return int(tmp[clampedIdx % 4u]);
#endif
}

Light EvaluateAdditionalLight(float3 positionWS, float4 lightPositionWS, half3 color,
                              float4 distanceAndSpotAttenuation, half3 spotDirection)
{
    Light light;
    float3 lightVector = lightPositionWS.xyz - positionWS * lightPositionWS.w;
    float distanceSqr = max(dot(lightVector, lightVector), HALF_MIN);
    half3 lightDirection = (half3)(lightVector * rsqrt(distanceSqr));

    float lightAtten = lightPositionWS.w > 0.5 ? rcp(distanceSqr) : 1.0;
    float factor = distanceSqr * distanceAndSpotAttenuation.x;
    float smoothFactor = saturate(1.0 - factor * factor);
    float distAtten = lightPositionWS.w > 0.5 ? (lightAtten * smoothFactor * smoothFactor) : 1.0;

    half SdotL = dot(spotDirection.xyz, lightDirection);
    half spotAtten = saturate(SdotL * distanceAndSpotAttenuation.z + distanceAndSpotAttenuation.w);
    spotAtten *= spotAtten;

    light.direction = lightDirection;
    light.color = color;
    light.distanceAttenuation = distAtten * spotAtten;
    light.shadowAttenuation = 1.0h;
    light.layerMask = 1u;
    return light;
}

Light GetAdditionalPerObjectLight(int perObjectLightIndex, float3 positionWS)
{
    int index = clamp(perObjectLightIndex, 0, MAX_VISIBLE_LIGHTS - 1);
    return EvaluateAdditionalLight(positionWS, _AdditionalLightsPosition[index],
        _AdditionalLightsColor[index].rgb, _AdditionalLightsAttenuation[index], _AdditionalLightsSpotDir[index].xyz);
}

Light GetAdditionalLight(uint i, float3 positionWS)
{
#if USE_FORWARD_PLUS
    int lightIndex = (int)i;
#else
    int lightIndex = GetPerObjectLightIndex(i);
#endif
    return GetAdditionalPerObjectLight(lightIndex, positionWS);
}

Light GetAdditionalLight(uint i, float3 positionWS, half4 shadowMask)
{
#if USE_FORWARD_PLUS
    int lightIndex = (int)i;
#else
    int lightIndex = GetPerObjectLightIndex(i);
#endif
    Light light = GetAdditionalPerObjectLight(lightIndex, positionWS);
    int safeIdx = clamp(lightIndex, 0, MAX_VISIBLE_LIGHTS - 1);
    light.shadowAttenuation = AdditionalLightShadow(safeIdx, positionWS, light.direction, shadowMask, _AdditionalLightsOcclusionProbes[safeIdx]);
    return light;
}

#endif
