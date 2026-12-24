// MIT License - Clean-room Unbound Universal RP procedural particle instancing helpers.
#ifndef UNBOUND_URP_PARTICLES_INSTANCING_INCLUDED
#define UNBOUND_URP_PARTICLES_INSTANCING_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

struct ParticleInstanceData
{
    float3x4 transform;
    uint color;
    float animFrame;
};

float4 unity_ParticleUVShiftData; // x: enabled, y: numTilesX, z: invNumTilesX, w: invNumTilesY
float unity_ParticleUseMeshColors;

#if defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
    StructuredBuffer<ParticleInstanceData> unity_ParticleInstanceData;
#endif

half4 UnpackParticleColor(uint packedColor)
{
    half4 c;
    c.r = (half)((packedColor      ) & 255u) / 255.0h;
    c.g = (half)((packedColor >>  8) & 255u) / 255.0h;
    c.b = (half)((packedColor >> 16) & 255u) / 255.0h;
    c.a = (half)((packedColor >> 24) & 255u) / 255.0h;
    return c;
}

void vertInstancingColor(inout half4 color)
{
#if defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
    ParticleInstanceData data = unity_ParticleInstanceData[unity_InstanceID];
    half4 instColor = UnpackParticleColor(data.color);
    color = (unity_ParticleUseMeshColors > 0.5) ? (color * instColor) : instColor;
#endif
}

void vertInstancingUVs(float2 uv, out float2 outUV, out float3 outUVBlend)
{
    outUV = uv;
    outUVBlend = float3(uv, 0.0);
#if defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
    if (unity_ParticleUVShiftData.x != 0.0)
    {
        ParticleInstanceData data = unity_ParticleInstanceData[unity_InstanceID];
        float frame = floor(data.animFrame);
        float blend = frac(data.animFrame);
        float tilesX = max(unity_ParticleUVShiftData.y, 1.0);
        float2 invTiles = unity_ParticleUVShiftData.zw;
        float2 tile0 = float2(fmod(frame, tilesX), floor(frame * invTiles.x));
        float2 tile1 = float2(fmod(frame + 1.0, tilesX), floor((frame + 1.0) * invTiles.x));
        outUV = (uv + tile0) * invTiles;
        outUVBlend = float3((uv + tile1) * invTiles, blend);
    }
#endif
}

void vertInstancingSetup()
{
#if defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
    ParticleInstanceData data = unity_ParticleInstanceData[unity_InstanceID];
    unity_ObjectToWorld._11_21_31_41 = float4(data.transform._11_21_31, 0.0);
    unity_ObjectToWorld._12_22_32_42 = float4(data.transform._12_22_32, 0.0);
    unity_ObjectToWorld._13_23_33_43 = float4(data.transform._13_23_33, 0.0);
    unity_ObjectToWorld._14_24_34_44 = float4(data.transform._14_24_34, 1.0);
#endif
}

#endif
