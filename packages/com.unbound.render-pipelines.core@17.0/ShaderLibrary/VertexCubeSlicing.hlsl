// Clean-room view-aligned cube slicing helper for ShaderLibrary/VertexCubeSlicing.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_VERTEXCUBESLICING_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_VERTEXCUBESLICING_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float3 ComputeCubeSliceVertex(uint vertexId, float3 boxCenter, float3 boxExtent, float3 viewDir, float sliceOffset)
{
    float3 up = abs(viewDir.y) < 0.99 ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
    float3 right = SafeNormalize(cross(up, viewDir));
    float3 orthoUp = cross(viewDir, right);
    float2 corner = float2((vertexId & 1u) ? 1.0 : -1.0, (vertexId & 2u) ? 1.0 : -1.0);
    float radius = length(boxExtent);
    return boxCenter + viewDir * (sliceOffset * radius) + (right * corner.x + orthoUp * corner.y) * radius;
}

#endif
