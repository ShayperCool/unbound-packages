#ifndef UNBOUND_RR_INTERSECT_STRUCTURES_HLSL
#define UNBOUND_RR_INTERSECT_STRUCTURES_HLSL

#include "math.hlsl"

struct RRInstance
{
    float4x4 worldToLocal;
    uint blasRootNodeIndex;
    uint blasVertexOffset;
    uint blasTriangleOffset;
    uint instanceID;
    uint mask;
    uint flags;
    uint pad0;
    uint pad1;
};

struct RRHitResult
{
    uint instanceID;
    uint primitiveIndex;
    float2 uvBarycentrics;
    float hitDistance;
    bool isFrontFace;
};

RRHitResult RRMakeInvalidHit()
{
    RRHitResult h;
    h.instanceID = RR_INVALID_ID;
    h.primitiveIndex = RR_INVALID_ID;
    h.uvBarycentrics = float2(0.0f, 0.0f);
    h.hitDistance = -1.0f;
    h.isFrontFace = false;
    return h;
}

#endif
