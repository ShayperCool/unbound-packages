// MIT License - Clean-room Unbound Universal RP Light Cookie format & type constants.
#ifndef UNBOUND_URP_LIGHT_COOKIE_TYPES_INCLUDED
#define UNBOUND_URP_LIGHT_COOKIE_TYPES_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

#define URP_LIGHT_COOKIE_FORMAT_NONE   0
#define URP_LIGHT_COOKIE_FORMAT_RGB    1
#define URP_LIGHT_COOKIE_FORMAT_ALPHA  2
#define URP_LIGHT_COOKIE_FORMAT_RED    3

#define URP_LIGHT_COOKIE_TYPE_SPOT        0
#define URP_LIGHT_COOKIE_TYPE_DIRECTIONAL 1
#define URP_LIGHT_COOKIE_TYPE_POINT       2

struct LightCookieAtlasUVRect
{
    float2 scale;
    float2 offset;
};

LightCookieAtlasUVRect DecodeLightCookieUVRect(float4 rect)
{
    LightCookieAtlasUVRect r;
    r.scale = rect.xy;
    r.offset = rect.zw;
    return r;
}

#endif
