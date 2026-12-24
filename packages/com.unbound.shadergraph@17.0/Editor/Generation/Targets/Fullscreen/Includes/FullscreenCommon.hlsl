#ifndef FULLSCREEN_COMMON_INCLUDED
#define FULLSCREEN_COMMON_INCLUDED

#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/Fullscreen/Includes/FullscreenShaderPass.cs.hlsl"

float2 GetFullScreenTriangleTexCoord(uint vertexID)
{
    return float2((vertexID << 1) & 2, vertexID & 2);
}

float4 GetFullScreenTriangleVertexPosition(uint vertexID, float z = 0.0f)
{
    float2 uv = GetFullScreenTriangleTexCoord(vertexID);
    return float4(uv * 2.0f - 1.0f, z, 1.0f);
}

#endif // FULLSCREEN_COMMON_INCLUDED
