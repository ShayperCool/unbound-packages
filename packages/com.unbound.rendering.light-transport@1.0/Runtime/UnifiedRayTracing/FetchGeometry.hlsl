#ifndef UNBOUND_UNIFIED_RT_FETCH_GEOMETRY_HLSL
#define UNBOUND_UNIFIED_RT_FETCH_GEOMETRY_HLSL

#include "Bindings.hlsl"
#include "Common/GeometryPool/GeometryPool.hlsl"

namespace UnifiedRT
{
    static const uint kGeomAttribPosition = 1u;
    static const uint kGeomAttribNormal = 2u;
    static const uint kGeomAttribTexCoord0 = 4u;
    static const uint kGeomAttribTexCoord1 = 8u;
    static const uint kGeomAttribFaceNormal = 16u;
    static const uint kGeomAttribAll = 31u;

    struct HitGeomAttributes
    {
        float3 position;
        float3 normal;
        float2 texCoord0;
        float2 texCoord1;
        float3 faceNormal;
    };

    StructuredBuffer<InstanceData> g_AccelStructInstanceList;

    InstanceData GetInstance(uint instanceID)
    {
        return g_AccelStructInstanceList[instanceID];
    }

    HitGeomAttributes FetchHitGeomAttributes(InstanceData instanceInfo, Hit hit, uint attribMask = kGeomAttribAll)
    {
        HitGeomAttributes attrs;
        attrs.position = float3(0.0f, 0.0f, 0.0f);
        attrs.normal = float3(0.0f, 1.0f, 0.0f);
        attrs.texCoord0 = float2(0.0f, 0.0f);
        attrs.texCoord1 = float2(0.0f, 0.0f);
        attrs.faceNormal = float3(0.0f, 1.0f, 0.0f);

        GeoPoolMeshChunk chunk = g_MeshList[instanceInfo.geometryIndex];
        uint idxBase = chunk.indexOffset + hit.primitiveIndex * 3u;
        uint i0 = chunk.vertexOffset + g_globalIndexBuffer[idxBase + 0u];
        uint i1 = chunk.vertexOffset + g_globalIndexBuffer[idxBase + 1u];
        uint i2 = chunk.vertexOffset + g_globalIndexBuffer[idxBase + 2u];

        GeoPoolVertex v0 = g_globalVertexBuffer[i0];
        GeoPoolVertex v1 = g_globalVertexBuffer[i1];
        GeoPoolVertex v2 = g_globalVertexBuffer[i2];

        float u = hit.uvBarycentrics.x;
        float v = hit.uvBarycentrics.y;
        float w = 1.0f - u - v;

        if ((attribMask & kGeomAttribPosition) != 0u)
            attrs.position = w * v0.position + u * v1.position + v * v2.position;

        float3 rawFaceNormal = cross(v1.position - v0.position, v2.position - v0.position);
        float faceLenSq = dot(rawFaceNormal, rawFaceNormal);
        float3 faceN = faceLenSq > 1e-20f ? (rawFaceNormal * rsqrt(faceLenSq)) : float3(0.0f, 1.0f, 0.0f);
        if ((attribMask & kGeomAttribFaceNormal) != 0u)
            attrs.faceNormal = faceN;

        if ((attribMask & kGeomAttribNormal) != 0u)
        {
            if ((chunk.flags & 1u) != 0u)
            {
                float3 interpN = w * v0.normal + u * v1.normal + v * v2.normal;
                float nLenSq = dot(interpN, interpN);
                attrs.normal = nLenSq > 1e-20f ? (interpN * rsqrt(nLenSq)) : faceN;
            }
            else
            {
                attrs.normal = faceN;
            }
        }

        if ((attribMask & kGeomAttribTexCoord0) != 0u)
            attrs.texCoord0 = w * v0.uv0 + u * v1.uv0 + v * v2.uv0;

        if ((attribMask & kGeomAttribTexCoord1) != 0u)
            attrs.texCoord1 = w * v0.uv1 + u * v1.uv1 + v * v2.uv1;

        return attrs;
    }

    HitGeomAttributes FetchHitGeomAttributesInWorldSpace(InstanceData instanceInfo, Hit hit, uint attribMask = kGeomAttribAll)
    {
        HitGeomAttributes attrs = FetchHitGeomAttributes(instanceInfo, hit, attribMask);
        if ((attribMask & kGeomAttribPosition) != 0u)
            attrs.position = mul(instanceInfo.localToWorld, float4(attrs.position, 1.0f)).xyz;

        if ((attribMask & kGeomAttribNormal) != 0u)
        {
            float3 wn = mul((float3x3)instanceInfo.localToWorldNormals, attrs.normal);
            float lenSq = dot(wn, wn);
            attrs.normal = lenSq > 1e-20f ? (wn * rsqrt(lenSq)) : attrs.normal;
        }

        if ((attribMask & kGeomAttribFaceNormal) != 0u)
        {
            float3 wfn = mul((float3x3)instanceInfo.localToWorldNormals, attrs.faceNormal);
            if (determinant((float3x3)instanceInfo.localToWorld) < 0.0f)
                wfn = -wfn;
            float lenSq = dot(wfn, wfn);
            attrs.faceNormal = lenSq > 1e-20f ? (wfn * rsqrt(lenSq)) : attrs.faceNormal;
        }

        return attrs;
    }
}

#endif
