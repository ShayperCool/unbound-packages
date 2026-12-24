#ifndef UNBOUND_RR_AABB_HLSL
#define UNBOUND_RR_AABB_HLSL

struct RRAabb
{
    float3 aabbMin;
    uint pad0;
    float3 aabbMax;
    uint pad1;
};

bool RRIntersectAabb(float3 origin, float3 invDir, float tMin, float tMax, float3 bmin, float3 bmax, out float tEnter)
{
    float3 t0 = (bmin - origin) * invDir;
    float3 t1 = (bmax - origin) * invDir;
    float3 tsmaller = min(t0, t1);
    float3 tbigger = max(t0, t1);

    float tNear = max(max(tsmaller.x, tsmaller.y), max(tsmaller.z, tMin));
    float tFar = min(min(tbigger.x, tbigger.y), min(tbigger.z, tMax));
    tEnter = tNear;
    return (tNear <= tFar) && (tFar >= tMin) && (tNear <= tMax);
}

#endif
