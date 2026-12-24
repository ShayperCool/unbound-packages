#ifndef UNBOUND_UNIFIED_RT_COMMON_HLSL
#define UNBOUND_UNIFIED_RT_COMMON_HLSL

#include "Bindings.hlsl"

#define K_T_MAX 400000.0f

namespace UnifiedRT
{
    float3 OffsetRayOrigin(float3 p, float3 n, float customOffset = 0.0f)
    {
        if (customOffset > 0.0f)
            return p + n * customOffset;

        const float origin = 1.0f / 32.0f;
        const float floatScale = 1.0f / 65536.0f;
        const float intScale = 256.0f;

        int3 of_i = int3(intScale * n.x, intScale * n.y, intScale * n.z);
        float3 p_i = float3(
            asfloat(asint(p.x) + ((p.x < 0.0f) ? -of_i.x : of_i.x)),
            asfloat(asint(p.y) + ((p.y < 0.0f) ? -of_i.y : of_i.y)),
            asfloat(asint(p.z) + ((p.z < 0.0f) ? -of_i.z : of_i.z)));

        return float3(
            abs(p.x) < origin ? p.x + floatScale * n.x : p_i.x,
            abs(p.y) < origin ? p.y + floatScale * n.y : p_i.y,
            abs(p.z) < origin ? p.z + floatScale * n.z : p_i.z);
    }
}

#endif
