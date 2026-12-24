// Clean-room Hi-Z occlusion test helpers for Runtime/GPUDriven/OcclusionTestCommon.hlsl.
#ifndef UNBOUND_CORE_GPUDRIVEN_OCCLUSIONTESTCOMMON_HLSL_INCLUDED
#define UNBOUND_CORE_GPUDRIVEN_OCCLUSIONTESTCOMMON_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/Runtime/GPUDriven/GeometryUtilities.hlsl"

bool IsBoundsVisibleAgainstHiZ(AABB box, float4x4 viewProj, Texture2D<float> hizPyramid, float2 pyramidSize, uint maxMip)
{
    float2 uvMin = float2(1.0, 1.0);
    float2 uvMax = float2(0.0, 0.0);
    float nearestDepth = 0.0;

    [unroll]
    for (uint c = 0u; c < 8u; c++)
    {
        float3 corner = box.center + float3(
            (c & 1u) != 0u ? box.extents.x : -box.extents.x,
            (c & 2u) != 0u ? box.extents.y : -box.extents.y,
            (c & 4u) != 0u ? box.extents.z : -box.extents.z
        );
        float4 clipPos = mul(viewProj, float4(corner, 1.0));
        if (clipPos.w <= 1e-5)
            return true;
        float3 ndc = clipPos.xyz / clipPos.w;
        float2 uv = saturate(ndc.xy * 0.5 + 0.5);
        uvMin = min(uvMin, uv);
        uvMax = max(uvMax, uv);
        nearestDepth = max(nearestDepth, ndc.z);
    }

    float2 rectPx = (uvMax - uvMin) * pyramidSize;
    uint mip = min((uint)ceil(log2(max(max(rectPx.x, rectPx.y), 1.0))), maxMip);
    uint2 mipDims = max(uint2(pyramidSize) >> mip, uint2(1u, 1u));
    uint2 p0 = min(uint2(uvMin * float2(mipDims)), mipDims - 1u);
    uint2 p1 = min(uint2(uvMax * float2(mipDims)), mipDims - 1u);

    float occ = min(
        min(hizPyramid.Load(int3(p0.x, p0.y, mip)), hizPyramid.Load(int3(p1.x, p0.y, mip))),
        min(hizPyramid.Load(int3(p0.x, p1.y, mip)), hizPyramid.Load(int3(p1.x, p1.y, mip)))
    );
    return nearestDepth >= occ;
}

#endif
