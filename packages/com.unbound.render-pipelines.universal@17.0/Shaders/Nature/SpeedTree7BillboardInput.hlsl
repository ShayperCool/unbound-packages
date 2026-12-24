// MIT License - Clean-room Unbound Universal RP SpeedTree 7 billboard input.
#ifndef UNBOUND_URP_SPEEDTREE7_BILLBOARD_INPUT_INCLUDED
#define UNBOUND_URP_SPEEDTREE7_BILLBOARD_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/Nature/SpeedTree7CommonInput.hlsl"

float3 unity_BillboardNormal;
float3 unity_BillboardTangent;
float4 unity_BillboardCameraParams; // x: camera angle, y: angle count, z: inv angle count
float4 unity_BillboardImageTexCoords[16];
float4 unity_BillboardSize;         // x: width, y: height, z: bottom

float2 ComputeSpeedTree7BillboardUV(float2 rawUV, float angleIndex)
{
    int idx = clamp((int)angleIndex, 0, 15);
    float4 rect = unity_BillboardImageTexCoords[idx];
    return rawUV * rect.zw + rect.xy;
}

float3 ComputeSpeedTree7BillboardPosOS(float2 cornerXY, float3 centerOS)
{
    float3 right = SafeNormalize(unity_BillboardTangent);
    float3 up = float3(0.0, 1.0, 0.0);
    return centerOS + right * (cornerXY.x * unity_BillboardSize.x) + up * (cornerXY.y * unity_BillboardSize.y + unity_BillboardSize.z);
}

#endif
