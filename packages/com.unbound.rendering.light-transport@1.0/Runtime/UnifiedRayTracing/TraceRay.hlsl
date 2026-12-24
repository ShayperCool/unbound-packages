#ifndef UNBOUND_UNIFIED_RT_TRACE_RAY_HLSL
#define UNBOUND_UNIFIED_RT_TRACE_RAY_HLSL

#include "Bindings.hlsl"

#ifndef UNIFIED_RT_BACKEND_HARDWARE
#include "Compute/RadeonRays/kernels/trace_ray.hlsl"
#endif

namespace UnifiedRT
{
    static const uint kRayFlagNone = 0u;
    static const uint kRayFlagCullBackFacingTriangles = 0x10u;
    static const uint kRayFlagCullFrontFacingTriangles = 0x20u;

    Hit TraceRayClosestHit(
        DispatchInfo dispatchInfo,
        RayTracingAccelStruct accelStruct,
        uint instanceMask,
        Ray ray,
        uint rayFlags)
    {
#ifdef UNIFIED_RT_BACKEND_HARDWARE
        RayDesc desc;
        desc.Origin = ray.origin;
        desc.TMin = ray.tMin;
        desc.Direction = ray.direction;
        desc.TMax = ray.tMax;

        Hit hit = MakeInvalidHit();
        return hit;
#else
        RRHitResult rr = RRTraceRay(ray.origin, ray.tMin, ray.direction, ray.tMax, instanceMask, rayFlags, false);
        Hit hit;
        hit.instanceID = rr.instanceID;
        hit.primitiveIndex = rr.primitiveIndex;
        hit.uvBarycentrics = rr.uvBarycentrics;
        hit.hitDistance = rr.hitDistance;
        hit.isFrontFace = rr.isFrontFace;
        return hit;
#endif
    }

    Hit TraceRayAnyHit(
        DispatchInfo dispatchInfo,
        RayTracingAccelStruct accelStruct,
        uint instanceMask,
        Ray ray,
        uint rayFlags)
    {
#ifdef UNIFIED_RT_BACKEND_HARDWARE
        Hit hit = MakeInvalidHit();
        return hit;
#else
        RRHitResult rr = RRTraceRay(ray.origin, ray.tMin, ray.direction, ray.tMax, instanceMask, rayFlags, true);
        Hit hit;
        hit.instanceID = rr.instanceID;
        hit.primitiveIndex = rr.primitiveIndex;
        hit.uvBarycentrics = rr.uvBarycentrics;
        hit.hitDistance = rr.hitDistance;
        hit.isFrontFace = rr.isFrontFace;
        return hit;
#endif
    }
}

#endif
