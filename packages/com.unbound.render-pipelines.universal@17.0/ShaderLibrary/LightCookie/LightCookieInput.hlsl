// MIT License - Clean-room Unbound Universal RP Light Cookie texture & uniform declarations.
#ifndef UNBOUND_URP_LIGHT_COOKIE_INPUT_INCLUDED
#define UNBOUND_URP_LIGHT_COOKIE_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LightCookie/LightCookieTypes.hlsl"

TEXTURE2D(_MainLightCookieTexture);
SAMPLER(sampler_MainLightCookieTexture);

TEXTURE2D(_AdditionalLightsCookieAtlasTexture);
SAMPLER(sampler_AdditionalLightsCookieAtlasTexture);

#if defined(SHADER_API_MOBILE)
    #define URP_MAX_COOKIE_LIGHTS 32
#else
    #define URP_MAX_COOKIE_LIGHTS 64
#endif

CBUFFER_START(LightCookies)
    float4x4 _MainLightWorldToLight;
    float _MainLightCookieTextureFormat;
    float _AdditionalLightsCookieAtlasTextureFormat;
    float4 _AdditionalLightsCookieEnableBits[8];
    float4x4 _AdditionalLightsWorldToLights[URP_MAX_COOKIE_LIGHTS];
    float4 _AdditionalLightsCookieAtlasUVRects[URP_MAX_COOKIE_LIGHTS];
    float4 _AdditionalLightsLightTypes[URP_MAX_COOKIE_LIGHTS / 4];
CBUFFER_END

bool IsMainLightCookieEnabled()
{
    return _MainLightCookieTextureFormat != URP_LIGHT_COOKIE_FORMAT_NONE;
}

bool IsLightCookieEnabled(int lightIndex)
{
    if (lightIndex < 0 || lightIndex >= URP_MAX_COOKIE_LIGHTS)
        return false;
    uint word = (uint)lightIndex >> 5u;
    uint bit = (uint)lightIndex & 31u;
    uint bits = asuint(_AdditionalLightsCookieEnableBits[word >> 2u][word & 3u]);
    return ((bits >> bit) & 1u) != 0u;
}

float4x4 GetLightCookieWorldToLightMatrix(int lightIndex)
{
    int safeIdx = clamp(lightIndex, 0, URP_MAX_COOKIE_LIGHTS - 1);
    return _AdditionalLightsWorldToLights[safeIdx];
}

float4 GetLightCookieAtlasUVRect(int lightIndex)
{
    int safeIdx = clamp(lightIndex, 0, URP_MAX_COOKIE_LIGHTS - 1);
    return _AdditionalLightsCookieAtlasUVRects[safeIdx];
}

int GetLightCookieLightType(int lightIndex)
{
    int safeIdx = clamp(lightIndex, 0, URP_MAX_COOKIE_LIGHTS - 1);
    return (int)_AdditionalLightsLightTypes[safeIdx >> 2][safeIdx & 3];
}

#endif
