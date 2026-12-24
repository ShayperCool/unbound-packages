// MIT License - Clean-room Unbound Universal RP shared C#/HLSL shader data types.
#ifndef UNBOUND_URP_SHADER_TYPES_CS_HLSL
#define UNBOUND_URP_SHADER_TYPES_CS_HLSL

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

#define URP_LIGHT_TYPE_SPOT        0
#define URP_LIGHT_TYPE_DIRECTIONAL 1
#define URP_LIGHT_TYPE_POINT       2

#define URP_MAX_SHADOW_CASCADES    4
#define URP_DEFAULT_TILE_SIZE      32

struct ShaderInputLightData
{
    float4 positionWS;
    float4 color;
    float4 attenuation;
    float4 spotDirection;
    float4 occlusionProbeChannels;
    uint layerMask;
};

struct ShaderInputReflectionProbeData
{
    float4 boxMax;
    float4 boxMin;
    float4 probePosition;
    float4 mipScaleOffset;
};

#endif
