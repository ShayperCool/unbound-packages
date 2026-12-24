#ifndef UNBOUND_RR_BVH2IL_HLSL
#define UNBOUND_RR_BVH2IL_HLSL

#include "math.hlsl"

struct RRBvhNode
{
    float3 aabbMin;
    uint leftOrFirstPrim;
    float3 aabbMax;
    uint rightOrPrimCount;
};

#endif
