#ifndef UNBOUND_GEOMETRY_POOL_DEFS_HLSL
#define UNBOUND_GEOMETRY_POOL_DEFS_HLSL

struct GeoPoolMeshChunk
{
    uint vertexOffset;
    uint indexOffset;
    uint vertexCount;
    uint indexCount;
    uint flags;
};

struct GeoPoolVertex
{
    float3 position;
    float3 normal;
    float2 uv0;
    float2 uv1;
};

#endif
