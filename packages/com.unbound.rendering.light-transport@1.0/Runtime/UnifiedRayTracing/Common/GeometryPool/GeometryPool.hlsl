#ifndef UNBOUND_GEOMETRY_POOL_HLSL
#define UNBOUND_GEOMETRY_POOL_HLSL

#include "GeometryPoolDefs.cs.hlsl"

StructuredBuffer<GeoPoolVertex> g_globalVertexBuffer;
StructuredBuffer<uint> g_globalIndexBuffer;
StructuredBuffer<GeoPoolMeshChunk> g_MeshList;
int g_globalVertexBufferStride;

GeoPoolVertex GeoPoolFetchVertex(uint index)
{
    return g_globalVertexBuffer[index];
}

#endif
