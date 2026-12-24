#ifndef UNBOUND_URP_SHADOWS_INCLUDED
#define UNBOUND_URP_SHADOWS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Shadow/ShadowSamplingTent.hlsl"

TEXTURE2D_SHADOW(_MainLightShadowmapTexture);
SAMPLER_CMP(sampler_MainLightShadowmapTexture);

TEXTURE2D_SHADOW(_AdditionalLightsShadowmapTexture);
SAMPLER_CMP(sampler_AdditionalLightsShadowmapTexture);

float4x4 _MainLightWorldToShadow[5];
float4 _CascadeShadowSplitSpheres0;
float4 _CascadeShadowSplitSpheres1;
float4 _CascadeShadowSplitSpheres2;
float4 _CascadeShadowSplitSpheres3;
float4 _CascadeShadowSplitSphereRadii;
float4 _MainLightShadowParams;
float4 _MainLightShadowmapSize;
float4 _ShadowBias;
float3 _LightDirection;
float4 _LightPosition;

float4x4 _AdditionalLightsWorldToShadow[MAX_VISIBLE_LIGHTS];
float4 _AdditionalShadowParams[MAX_VISIBLE_LIGHTS];    // x: strength, y: filter quality (0 for hard), z: isPoint, w: firstSliceIndex (-1 = none)
float4 _AdditionalShadowBounds[MAX_VISIBLE_LIGHTS];    // xy: tile uv min, zw: tile uv max
float4 _AdditionalShadowmapSize;                       // xy: 1/res, zw: res

half4 GetMainLightShadowParams()
{
    return (half4)_MainLightShadowParams;
}

half GetMainLightShadowStrength()
{
    return (half)_MainLightShadowParams.x;
}

half ComputeCascadeIndex(float3 positionWS)
{
    float3 fromCenter0 = positionWS - _CascadeShadowSplitSpheres0.xyz;
    float3 fromCenter1 = positionWS - _CascadeShadowSplitSpheres1.xyz;
    float3 fromCenter2 = positionWS - _CascadeShadowSplitSpheres2.xyz;
    float3 fromCenter3 = positionWS - _CascadeShadowSplitSpheres3.xyz;
    float4 distances2 = float4(
        dot(fromCenter0, fromCenter0),
        dot(fromCenter1, fromCenter1),
        dot(fromCenter2, fromCenter2),
        dot(fromCenter3, fromCenter3));

    half4 weights = half4(distances2 < _CascadeShadowSplitSphereRadii);
    weights.yzw = saturate(weights.yzw - weights.xyz);
    return half(4.0) - dot(weights, half4(4, 3, 2, 1));
}

float4 TransformWorldToShadowCoord(float3 positionWS)
{
    #ifdef _MAIN_LIGHT_SHADOWS_CASCADE
        half cascadeIndex = ComputeCascadeIndex(positionWS);
    #else
        half cascadeIndex = 0;
    #endif
    if (cascadeIndex >= 4.0)
        return float4(-1.0, -1.0, -1.0, 0.0);
    float4 shadowCoord = mul(_MainLightWorldToShadow[int(cascadeIndex)], float4(positionWS, 1.0));
    return float4(shadowCoord.xyz, 0.0);
}

float4 GetShadowCoord(VertexPositionInputs vertexInput)
{
    return TransformWorldToShadowCoord(vertexInput.positionWS);
}

bool IsDirectionalLight()
{
    // _ShadowBias.z carries (float)LightType: Directional = 1, Spot = 0, Point = 2
    return _ShadowBias.z == 1.0;
}

float3 ApplyShadowBias(float3 positionWS, float3 normalWS, float3 lightDirection)
{
    float invNdotL = 1.0 - saturate(dot(lightDirection, normalWS));
    float scale = invNdotL * _ShadowBias.y;
    positionWS = lightDirection * _ShadowBias.xxx + positionWS;
    positionWS = normalWS * scale.xxx + positionWS;
    return positionWS;
}

float4 ApplyShadowClamping(float4 positionCS)
{
    #if defined(UNITY_REVERSED_Z)
        float clamped = min(positionCS.z, positionCS.w * UNITY_NEAR_CLIP_VALUE);
    #else
        float clamped = max(positionCS.z, positionCS.w * UNITY_NEAR_CLIP_VALUE);
    #endif
    // Pancake-clamp ONLY directional light shadow casters; never clamp Point or Spot shadow casters
    positionCS.z = lerp(positionCS.z, clamped, IsDirectionalLight() ? 1.0 : 0.0);
    return positionCS;
}

half SampleShadowAtlas(TEXTURE2D_SHADOW(atlas), SAMPLER_CMP(comparison), float4 size,
    float3 shadowCoord, float4 tileBounds, half quality)
{
    #if defined(_SHADOWS_SOFT)
        if (quality > 2.5h)
        {
            float weights[16];
            float2 taps[16];
            SampleShadow_ComputeSamples_Tent_7x7(size, shadowCoord.xy, weights, taps);
            float sum = 0.0;
            [unroll] for (int i = 0; i < 16; ++i)
            {
                float2 uv = clamp(taps[i], tileBounds.xy, tileBounds.zw);
                sum += weights[i] * SAMPLE_TEXTURE2D_SHADOW(atlas, comparison, float3(uv, shadowCoord.z));
            }
            return (half)sum;
        }
        if (quality > 1.5h)
        {
            float weights[9];
            float2 taps[9];
            SampleShadow_ComputeSamples_Tent_5x5(size, shadowCoord.xy, weights, taps);
            float sum = 0.0;
            [unroll] for (int i = 0; i < 9; ++i)
            {
                float2 uv = clamp(taps[i], tileBounds.xy, tileBounds.zw);
                sum += weights[i] * SAMPLE_TEXTURE2D_SHADOW(atlas, comparison, float3(uv, shadowCoord.z));
            }
            return (half)sum;
        }
        if (quality > 0.5h)
        {
            float2 texel = size.xy * 0.5;
            half atten = 0.0h;
            float2 uv0 = clamp(shadowCoord.xy + float2(-texel.x, -texel.y), tileBounds.xy, tileBounds.zw);
            float2 uv1 = clamp(shadowCoord.xy + float2( texel.x, -texel.y), tileBounds.xy, tileBounds.zw);
            float2 uv2 = clamp(shadowCoord.xy + float2(-texel.x,  texel.y), tileBounds.xy, tileBounds.zw);
            float2 uv3 = clamp(shadowCoord.xy + float2( texel.x,  texel.y), tileBounds.xy, tileBounds.zw);
            atten += SAMPLE_TEXTURE2D_SHADOW(atlas, comparison, float3(uv0, shadowCoord.z));
            atten += SAMPLE_TEXTURE2D_SHADOW(atlas, comparison, float3(uv1, shadowCoord.z));
            atten += SAMPLE_TEXTURE2D_SHADOW(atlas, comparison, float3(uv2, shadowCoord.z));
            atten += SAMPLE_TEXTURE2D_SHADOW(atlas, comparison, float3(uv3, shadowCoord.z));
            return atten * 0.25h;
        }
    #endif
    return SAMPLE_TEXTURE2D_SHADOW(atlas, comparison, shadowCoord);
}

half SampleShadowmapFiltered(float4 shadowCoord)
{
    return SampleShadowAtlas(_MainLightShadowmapTexture, sampler_MainLightShadowmapTexture,
        _MainLightShadowmapSize, shadowCoord.xyz, float4(0, 0, 1, 1), (half)_MainLightShadowParams.y);
}

half SampleAdditionalShadowmapFiltered(float3 shadowCoord, float4 tileBounds, half quality)
{
    return SampleShadowAtlas(_AdditionalLightsShadowmapTexture, sampler_AdditionalLightsShadowmapTexture,
        _AdditionalShadowmapSize, shadowCoord, tileBounds, quality);
}

float4 _AdditionalShadowFadeParams;

half ShadowDistanceFade(float3 positionWS, float2 ramp)
{
    float3 delta = positionWS - _WorldSpaceCameraPos;
    return (half)saturate(dot(delta, delta) * ramp.x + ramp.y);
}

half GetMainLightShadowFade(float3 positionWS)
{
    return ShadowDistanceFade(positionWS, _MainLightShadowParams.zw);
}

half GetAdditionalLightShadowFade(float3 positionWS)
{
    return ShadowDistanceFade(positionWS, _AdditionalShadowFadeParams.xy);
}

half MainLightRealtimeShadow(float4 shadowCoord)
{
    #if !defined(_MAIN_LIGHT_SHADOWS) && !defined(_MAIN_LIGHT_SHADOWS_CASCADE)
        return 1.0h;
    #else
        if (_MainLightShadowParams.x <= 0.0001)
            return 1.0h;
        if (shadowCoord.x <= 0.0 || shadowCoord.x >= 1.0 || shadowCoord.y <= 0.0 || shadowCoord.y >= 1.0 || shadowCoord.z <= 0.0 || shadowCoord.z >= 1.0)
            return 1.0h;

        half atten = SampleShadowmapFiltered(shadowCoord);
        half shadowStrength = (half)_MainLightShadowParams.x;
        return lerp(1.0h, atten, shadowStrength);
    #endif
}

half MainLightShadow(float4 shadowCoord, float3 positionWS, half4 shadowMask, half4 occlusionProbeChannels)
{
    return lerp(MainLightRealtimeShadow(shadowCoord), 1.0h, GetMainLightShadowFade(positionWS));
}

int UnboundCubeMapFaceID(float3 dir)
{
    float3 absDir = abs(dir);
    if (absDir.x >= absDir.y && absDir.x >= absDir.z)
        return dir.x >= 0.0 ? 0 : 1;
    if (absDir.y >= absDir.x && absDir.y >= absDir.z)
        return dir.y >= 0.0 ? 2 : 3;
    return dir.z >= 0.0 ? 4 : 5;
}

half AdditionalLightRealtimeShadow(int lightIndex, float3 positionWS, half3 lightDirection)
{
    #if !defined(_ADDITIONAL_LIGHT_SHADOWS)
        return 1.0h;
    #else
        if (lightIndex < 0 || lightIndex >= MAX_VISIBLE_LIGHTS)
            return 1.0h;
        float4 sp = _AdditionalShadowParams[lightIndex];
        if (sp.x <= 0.0001 || sp.w < 0.0)
            return 1.0h;

        int slice = int(sp.w);
        if (sp.z > 0.5)
            slice += UnboundCubeMapFaceID(-(float3)lightDirection);
        if (slice < 0 || slice >= MAX_VISIBLE_LIGHTS)
            return 1.0h;

        float4 shadowCoord = mul(_AdditionalLightsWorldToShadow[slice], float4(positionWS, 1.0));
        if (shadowCoord.w <= 1e-5)
            return 1.0h;
        shadowCoord.xyz /= shadowCoord.w;

        float4 bounds = _AdditionalShadowBounds[slice];
        if (shadowCoord.z <= 0.0 || shadowCoord.z >= 1.0)
            return 1.0h;
        if (sp.z > 0.5)
        {
            // Point cubemap face: clamp UV to tile bounds so cube edges have zero unshadowed seams
            shadowCoord.xy = clamp(shadowCoord.xy, bounds.xy, bounds.zw);
        }
        else if (shadowCoord.x < bounds.x || shadowCoord.x > bounds.z || shadowCoord.y < bounds.y || shadowCoord.y > bounds.w)
        {
            return 1.0h;
        }

        half atten = SampleAdditionalShadowmapFiltered(shadowCoord.xyz, bounds, (half)sp.y);
        return lerp(1.0h, atten, (half)sp.x);
    #endif
}

half AdditionalLightShadow(int lightIndex, float3 positionWS, half3 lightDirection, half4 shadowMask, half4 occlusionProbeChannels)
{
    return lerp(AdditionalLightRealtimeShadow(lightIndex, positionWS, lightDirection), 1.0h, GetAdditionalLightShadowFade(positionWS));
}

#endif
