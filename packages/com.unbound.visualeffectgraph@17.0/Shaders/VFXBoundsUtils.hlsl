#ifndef UNBOUND_VFX_BOUNDS_UTILS_HLSL
#define UNBOUND_VFX_BOUNDS_UTILS_HLSL

struct AABB
{
    float3 min;
    float3 max;
};

uint VFXFloatToSortableUint(float f)
{
    uint u = asuint(f);
    uint mask = (u & 0x80000000u) != 0u ? 0xFFFFFFFFu : 0x80000000u;
    return u ^ mask;
}

float VFXSortableUintToFloat(uint u)
{
    uint mask = (u & 0x80000000u) != 0u ? 0x80000000u : 0xFFFFFFFFu;
    return asfloat(u ^ mask);
}

void InitReduction(out AABB aabb)
{
    aabb.min = float3(3.402823466e+38f, 3.402823466e+38f, 3.402823466e+38f);
    aabb.max = float3(-3.402823466e+38f, -3.402823466e+38f, -3.402823466e+38f);
}

void PerformBoundsReduction(inout AABB aabb, float3 pos, float3 halfSize)
{
    aabb.min = min(aabb.min, pos - halfSize);
    aabb.max = max(aabb.max, pos + halfSize);
}

void FillAabbBuffer(RWStructuredBuffer<uint> boundsBuffer, AABB aabb)
{
    if (aabb.min.x <= aabb.max.x)
    {
        InterlockedMin(boundsBuffer[0], VFXFloatToSortableUint(aabb.min.x));
        InterlockedMin(boundsBuffer[1], VFXFloatToSortableUint(aabb.min.y));
        InterlockedMin(boundsBuffer[2], VFXFloatToSortableUint(aabb.min.z));
        InterlockedMax(boundsBuffer[3], VFXFloatToSortableUint(aabb.max.x));
        InterlockedMax(boundsBuffer[4], VFXFloatToSortableUint(aabb.max.y));
        InterlockedMax(boundsBuffer[5], VFXFloatToSortableUint(aabb.max.z));
    }
}

#endif // UNBOUND_VFX_BOUNDS_UTILS_HLSL
