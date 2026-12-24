#ifndef UNBOUND_UNIFIED_RT_BINDINGS_HLSL
#define UNBOUND_UNIFIED_RT_BINDINGS_HLSL

#ifndef UNIFIED_RT_GROUP_SIZE_X
#define UNIFIED_RT_GROUP_SIZE_X 16
#endif
#ifndef UNIFIED_RT_GROUP_SIZE_Y
#define UNIFIED_RT_GROUP_SIZE_Y 8
#endif
#ifndef UNIFIED_RT_GROUP_SIZE_Z
#define UNIFIED_RT_GROUP_SIZE_Z 1
#endif

namespace UnifiedRT
{
    struct Ray
    {
        float3 origin;
        float tMin;
        float3 direction;
        float tMax;
    };

    struct Hit
    {
        uint instanceID;
        uint primitiveIndex;
        float2 uvBarycentrics;
        float hitDistance;
        bool isFrontFace;

        bool IsValid()
        {
            return instanceID != 0xFFFFFFFFu;
        }

#ifdef UNIFIED_RT_BACKEND_HARDWARE
        static Hit Invalid()
        {
            Hit h;
            h.instanceID = 0xFFFFFFFFu;
            h.primitiveIndex = 0xFFFFFFFFu;
            h.uvBarycentrics = float2(0.0f, 0.0f);
            h.hitDistance = -1.0f;
            h.isFrontFace = false;
            return h;
        }
#endif
    };

#ifndef UNIFIED_RT_BACKEND_HARDWARE
    Hit Invalid()
    {
        Hit h;
        h.instanceID = 0xFFFFFFFFu;
        h.primitiveIndex = 0xFFFFFFFFu;
        h.uvBarycentrics = float2(0.0f, 0.0f);
        h.hitDistance = -1.0f;
        h.isFrontFace = false;
        return h;
    }
#endif

    Hit MakeInvalidHit()
    {
        Hit h;
        h.instanceID = 0xFFFFFFFFu;
        h.primitiveIndex = 0xFFFFFFFFu;
        h.uvBarycentrics = float2(0.0f, 0.0f);
        h.hitDistance = -1.0f;
        h.isFrontFace = false;
        return h;
    }

    struct InstanceData
    {
        float4x4 localToWorld;
        float4x4 previousLocalToWorld;
        float4x4 localToWorldNormals;
        uint renderingLayerMask;
        uint instanceMask;
        uint userMaterialID;
        uint geometryIndex;
    };

    struct DispatchInfo
    {
        uint3 dispatchThreadID;
        uint localThreadIndex;
        uint3 dispatchDimensionsInThreads;
        uint globalThreadIndex;
    };

#ifdef UNIFIED_RT_BACKEND_HARDWARE
    typedef RaytracingAccelerationStructure RayTracingAccelStruct;
#else
    struct RayTracingAccelStruct
    {
        uint handle;
    };

    RayTracingAccelStruct MakeAccelStruct(uint handle)
    {
        RayTracingAccelStruct a;
        a.handle = handle;
        return a;
    }
#endif
}

#ifdef UNIFIED_RT_BACKEND_HARDWARE
#define UNIFIED_RT_DECLARE_ACCEL_STRUCT(name) RaytracingAccelerationStructure name
#define UNIFIED_RT_GET_ACCEL_STRUCT(name) name
#else
// Compute/WGSL backend binds the active acceleration structure's buffers into g_URT_* globals
// (WGSL forbids StructuredBuffer handles inside struct fields).
#define UNIFIED_RT_DECLARE_ACCEL_STRUCT(name) static const uint name##_urt_accel = 0u
#define UNIFIED_RT_GET_ACCEL_STRUCT(name) UnifiedRT::MakeAccelStruct(name##_urt_accel)
#endif

#endif
