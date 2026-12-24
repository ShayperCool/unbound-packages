#ifndef UNBOUND_RR_TRACE_RAY_HLSL
#define UNBOUND_RR_TRACE_RAY_HLSL

#include "aabb.hlsl"
#include "bvh2il.hlsl"
#include "intersect_structures.hlsl"
#include "intersector_common.hlsl"
#include "math.hlsl"
#include "transform.hlsl"
#include "triangle_mesh.hlsl"

StructuredBuffer<RRBvhNode> g_URT_TlasNodes;
StructuredBuffer<RRInstance> g_URT_Instances;
StructuredBuffer<RRBvhNode> g_URT_BlasNodes;
StructuredBuffer<float3> g_URT_BlasVertices;
StructuredBuffer<RRTriangleIndices> g_URT_BlasTriangles;
uint g_URT_InstanceCount;

RRHitResult RRTraceRay(
    float3 rayOrigin,
    float tMin,
    float3 rayDirection,
    float tMax,
    uint instanceMask,
    uint rayFlags,
    bool acceptFirstHit)
{
    RRHitResult best = RRMakeInvalidHit();
    if (g_URT_InstanceCount == 0u)
        return best;

    if (RRIsNanFloat3(rayOrigin) || RRIsNanFloat3(rayDirection) || RRIsNanFloat(tMin) || RRIsNanFloat(tMax) || !(tMin <= tMax))
        return best;

    float closestT = tMax;
    float3 worldInvDir = RRSafeInvDir(rayDirection);

    RRBvhNode tlasRoot = g_URT_TlasNodes[0u];
    float rootEnter;
    if (!RRIntersectAabb(rayOrigin, worldInvDir, tMin, closestT, tlasRoot.aabbMin, tlasRoot.aabbMax, rootEnter))
        return best;

    uint tlasStack[64];
    int tlasTop = 0;
    tlasStack[tlasTop++] = 0u;

    while (tlasTop > 0)
    {
        uint tlasNodeIdx = tlasStack[--tlasTop];
        RRBvhNode tlasNode = g_URT_TlasNodes[tlasNodeIdx];

        if ((tlasNode.rightOrPrimCount & RR_BVH_LEAF_FLAG) != 0u)
        {
            uint firstInst = tlasNode.leftOrFirstPrim;
            uint instCount = tlasNode.rightOrPrimCount & ~RR_BVH_LEAF_FLAG;

            for (uint ii = 0u; ii < instCount; ii++)
            {
                RRInstance inst = g_URT_Instances[firstInst + ii];
                if ((inst.mask & instanceMask) == 0u)
                    continue;

                float3 localOrigin = RRTransformPoint(inst.worldToLocal, rayOrigin);
                float3 localDir = RRTransformVector(inst.worldToLocal, rayDirection);
                float3 localInvDir = RRSafeInvDir(localDir);

                RRBvhNode blasRoot = g_URT_BlasNodes[inst.blasRootNodeIndex];
                float blasRootEnter;
                if (!RRIntersectAabb(localOrigin, localInvDir, tMin, closestT, blasRoot.aabbMin, blasRoot.aabbMax, blasRootEnter))
                    continue;

                uint blasStack[64];
                int blasTop = 0;
                blasStack[blasTop++] = 0u;

                while (blasTop > 0)
                {
                    uint relNodeIdx = blasStack[--blasTop];
                    RRBvhNode blasNode = g_URT_BlasNodes[inst.blasRootNodeIndex + relNodeIdx];

                    if ((blasNode.rightOrPrimCount & RR_BVH_LEAF_FLAG) != 0u)
                    {
                        uint firstTri = blasNode.leftOrFirstPrim;
                        uint triCount = blasNode.rightOrPrimCount & ~RR_BVH_LEAF_FLAG;

                        for (uint ti = 0u; ti < triCount; ti++)
                        {
                            RRTriangleIndices tri = g_URT_BlasTriangles[inst.blasTriangleOffset + firstTri + ti];
                            float3 v0 = g_URT_BlasVertices[inst.blasVertexOffset + tri.i0];
                            float3 v1 = g_URT_BlasVertices[inst.blasVertexOffset + tri.i1];
                            float3 v2 = g_URT_BlasVertices[inst.blasVertexOffset + tri.i2];

                            float hitT;
                            float2 hitUV;
                            bool hitFront;
                            if (RRIntersectTriangle(
                                localOrigin, localDir, tMin, closestT,
                                v0, v1, v2,
                                inst.flags, rayFlags,
                                hitT, hitUV, hitFront))
                            {
                                closestT = hitT;
                                best.instanceID = inst.instanceID;
                                best.primitiveIndex = tri.originalPrimitiveIndex;
                                best.uvBarycentrics = hitUV;
                                best.hitDistance = hitT;
                                best.isFrontFace = hitFront;

                                if (acceptFirstHit || ((rayFlags & RR_RAY_FLAG_ACCEPT_FIRST_HIT) != 0u))
                                    return best;
                            }
                        }
                    }
                    else
                    {
                        uint leftIdx = blasNode.leftOrFirstPrim;
                        uint rightIdx = blasNode.rightOrPrimCount;
                        RRBvhNode leftNode = g_URT_BlasNodes[inst.blasRootNodeIndex + leftIdx];
                        RRBvhNode rightNode = g_URT_BlasNodes[inst.blasRootNodeIndex + rightIdx];

                        float tL, tR;
                        bool hitL = RRIntersectAabb(localOrigin, localInvDir, tMin, closestT, leftNode.aabbMin, leftNode.aabbMax, tL);
                        bool hitR = RRIntersectAabb(localOrigin, localInvDir, tMin, closestT, rightNode.aabbMin, rightNode.aabbMax, tR);

                        if (hitL && hitR)
                        {
                            // Push farther child first so nearer child is popped first.
                            if (tL <= tR)
                            {
                                if (blasTop + 2 <= 64) { blasStack[blasTop++] = rightIdx; blasStack[blasTop++] = leftIdx; }
                            }
                            else
                            {
                                if (blasTop + 2 <= 64) { blasStack[blasTop++] = leftIdx; blasStack[blasTop++] = rightIdx; }
                            }
                        }
                        else if (hitL)
                        {
                            if (blasTop + 1 <= 64) blasStack[blasTop++] = leftIdx;
                        }
                        else if (hitR)
                        {
                            if (blasTop + 1 <= 64) blasStack[blasTop++] = rightIdx;
                        }
                    }
                }
            }
        }
        else
        {
            uint leftIdx = tlasNode.leftOrFirstPrim;
            uint rightIdx = tlasNode.rightOrPrimCount;
            RRBvhNode leftNode = g_URT_TlasNodes[leftIdx];
            RRBvhNode rightNode = g_URT_TlasNodes[rightIdx];

            float tL, tR;
            bool hitL = RRIntersectAabb(rayOrigin, worldInvDir, tMin, closestT, leftNode.aabbMin, leftNode.aabbMax, tL);
            bool hitR = RRIntersectAabb(rayOrigin, worldInvDir, tMin, closestT, rightNode.aabbMin, rightNode.aabbMax, tR);

            if (hitL && hitR)
            {
                if (tL <= tR)
                {
                    if (tlasTop + 2 <= 64) { tlasStack[tlasTop++] = rightIdx; tlasStack[tlasTop++] = leftIdx; }
                }
                else
                {
                    if (tlasTop + 2 <= 64) { tlasStack[tlasTop++] = leftIdx; tlasStack[tlasTop++] = rightIdx; }
                }
            }
            else if (hitL)
            {
                if (tlasTop + 1 <= 64) tlasStack[tlasTop++] = leftIdx;
            }
            else if (hitR)
            {
                if (tlasTop + 1 <= 64) tlasStack[tlasTop++] = rightIdx;
            }
        }
    }

    return best;
}

#endif
