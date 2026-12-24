#ifndef UNBOUND_VFX_COMMON_OUTPUT_HLSL
#define UNBOUND_VFX_COMMON_OUTPUT_HLSL

// Planar primitive local positions & UVs
float2 VFXGetQuadVertexPosition(uint vertexIndex)
{
    // 0: (-0.5,-0.5), 1: (-0.5,0.5), 2: (0.5,-0.5), 3: (0.5,0.5)
    // Matches Primitive.Quad indices { 0, 2, 1, 1, 2, 3 }
    uint corner = vertexIndex & 3u;
    float x = (corner & 2u) ? 0.5f : -0.5f;
    float y = (corner & 1u) ? 0.5f : -0.5f;
    return float2(x, y);
}

float2 VFXGetTriangleVertexPosition(uint vertexIndex)
{
    uint corner = vertexIndex % 3u;
    if (corner == 0u) return float2(-0.5f, -0.5f);
    if (corner == 1u) return float2(0.5f, -0.5f);
    return float2(0.0f, 0.5f);
}

float2 VFXGetOctagonVertexPosition(uint vertexIndex, float cropFactor)
{
    // 8 vertices ordered CCW around the square [-0.5, 0.5]^2 with chamfered corners
    // Matches Primitive.Octagon indices { 0,1,7, 1,2,7, 2,6,7, 2,3,6, 3,5,6, 3,4,5 }
    float c = clamp(cropFactor, 0.0f, 0.5f);
    float k = 0.5f - c;
    uint corner = vertexIndex & 7u;
    switch (corner)
    {
        case 0u: return float2(-k, -0.5f);
        case 1u: return float2( k, -0.5f);
        case 2u: return float2( 0.5f, -k);
        case 3u: return float2( 0.5f,  k);
        case 4u: return float2( k,  0.5f);
        case 5u: return float2(-k,  0.5f);
        case 6u: return float2(-0.5f,  k);
        default: return float2(-0.5f, -k);
    }
}

float3 VFXGetHexahedronVertexPosition(uint vertexIndex)
{
    // 8 cube corners matching Primitive.Hexahedron: x from bit 0, y from bit 1, z from bit 2
    uint corner = vertexIndex & 7u;
    float x = (corner & 1u) != 0u ? 0.5f : -0.5f;
    float y = (corner & 2u) != 0u ? 0.5f : -0.5f;
    float z = (corner & 4u) != 0u ? 0.5f : -0.5f;
    return float3(x, y, z);
}

float2 VFXGetFlipbookUV(float2 baseUV, float texIndex, float2 flipBookSize)
{
    float2 invSize = rcp(max(flipBookSize, float2(1.0f, 1.0f)));
    float idx = floor(max(texIndex, 0.0f));
    float col = fmod(idx, flipBookSize.x);
    float row = floor(idx * invSize.x);
    float2 tileOffset = float2(col, flipBookSize.y - 1.0f - fmod(row, flipBookSize.y));
    return (baseUV + tileOffset) * invSize;
}

void VFXClipFragmentColor(float alpha, float threshold)
{
    clip(alpha - threshold);
}

float4 VFXGetFragmentColor(float4 particleColor, float4 texSample)
{
    return particleColor * texSample;
}

#endif // UNBOUND_VFX_COMMON_OUTPUT_HLSL
