// MIT License - Clean-room Unbound Universal RP Light Cookie projection & sampling.
#ifndef UNBOUND_URP_LIGHT_COOKIE_INCLUDED
#define UNBOUND_URP_LIGHT_COOKIE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LightCookie/LightCookieInput.hlsl"

half3 FormatLightCookieSample(half4 rawColor, float format)
{
    if (format == URP_LIGHT_COOKIE_FORMAT_ALPHA)
        return rawColor.aaa;
    if (format == URP_LIGHT_COOKIE_FORMAT_RED)
        return rawColor.rrr;
    return rawColor.rgb;
}

float2 ComputeLightCookieUVDirectional(float4x4 worldToLight, float3 samplePositionWS, float4 atlasUVRect)
{
    float2 uv = mul(worldToLight, float4(samplePositionWS, 1.0)).xy;
    uv = frac(uv + 0.5);
    return uv * atlasUVRect.xy + atlasUVRect.zw;
}

float2 ComputeLightCookieUVSpot(float4x4 worldToLight, float3 samplePositionWS, float4 atlasUVRect)
{
    float4 posLS = mul(worldToLight, float4(samplePositionWS, 1.0));
    float2 uv = posLS.xy / max(abs(posLS.w), FLT_EPS);
    uv = saturate(uv * 0.5 + 0.5);
    return uv * atlasUVRect.xy + atlasUVRect.zw;
}

float2 ComputeLightCookieUVPoint(float4x4 worldToLight, float3 samplePositionWS, float4 atlasUVRect)
{
    float3 dirLS = SafeNormalize(mul(worldToLight, float4(samplePositionWS, 1.0)).xyz);
    float2 uv = PackNormalOctRectEncode(dirLS);
    return uv * atlasUVRect.xy + atlasUVRect.zw;
}

half3 SampleMainLightCookie(float3 samplePositionWS)
{
#if defined(_LIGHT_COOKIES)
    if (!IsMainLightCookieEnabled())
        return half3(1.0h, 1.0h, 1.0h);
    float2 uv = ComputeLightCookieUVDirectional(_MainLightWorldToLight, samplePositionWS, float4(1.0, 1.0, 0.0, 0.0));
    half4 raw = (half4)SAMPLE_TEXTURE2D(_MainLightCookieTexture, sampler_MainLightCookieTexture, uv);
    return FormatLightCookieSample(raw, _MainLightCookieTextureFormat);
#else
    return half3(1.0h, 1.0h, 1.0h);
#endif
}

half3 SampleAdditionalLightCookie(int perObjectLightIndex, float3 samplePositionWS)
{
#if defined(_LIGHT_COOKIES)
    if (!IsLightCookieEnabled(perObjectLightIndex))
        return half3(1.0h, 1.0h, 1.0h);
    float4x4 worldToLight = GetLightCookieWorldToLightMatrix(perObjectLightIndex);
    float4 uvRect = GetLightCookieAtlasUVRect(perObjectLightIndex);
    int lightType = GetLightCookieLightType(perObjectLightIndex);
    float2 uv;
    if (lightType == URP_LIGHT_COOKIE_TYPE_SPOT)
        uv = ComputeLightCookieUVSpot(worldToLight, samplePositionWS, uvRect);
    else if (lightType == URP_LIGHT_COOKIE_TYPE_POINT)
        uv = ComputeLightCookieUVPoint(worldToLight, samplePositionWS, uvRect);
    else
        uv = ComputeLightCookieUVDirectional(worldToLight, samplePositionWS, uvRect);
    half4 raw = (half4)SAMPLE_TEXTURE2D(_AdditionalLightsCookieAtlasTexture, sampler_AdditionalLightsCookieAtlasTexture, uv);
    return FormatLightCookieSample(raw, _AdditionalLightsCookieAtlasTextureFormat);
#else
    return half3(1.0h, 1.0h, 1.0h);
#endif
}

#endif
