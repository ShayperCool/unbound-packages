using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Mathematics;

namespace UnityEngine.U2D.Common.UTess
{
    internal struct DelaEdgeCompare : IComparer<int4>
    {
        public int Compare(int4 a, int4 b)
        {
            int i = a.x - b.x;
            if (i != 0) return i;
            i = a.y - b.y;
            if (i != 0) return i;
            i = a.z - b.z;
            if (i != 0) return i;
            return a.w - b.w;
        }
    }

    internal unsafe struct ModuleHandle
    {
        private const double k_OrientEpsilon = 1.1102230246251565e-16;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Copy<T>(NativeArray<T> src, int srcIndex, NativeArray<T> dst, int dstIndex, int length) where T : struct
        {
            if (length <= 0)
                return;
            int stride = UnsafeUtility.SizeOf<T>();
            byte* srcPtr = (byte*)NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(src) + (long)srcIndex * stride;
            byte* dstPtr = (byte*)NativeArrayUnsafeUtility.GetUnsafePtr(dst) + (long)dstIndex * stride;
            UnsafeUtility.MemCpy(dstPtr, srcPtr, (long)length * stride);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Copy<T>(NativeArray<T> src, NativeArray<T> dst, int length) where T : struct
        {
            Copy(src, 0, dst, 0, length);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static float OrientFast(float2 a, float2 b, float2 c)
        {
            double det = ((double)b.y - a.y) * ((double)c.x - b.x) - ((double)b.x - a.x) * ((double)c.y - b.y);
            if (math.abs(det) < k_OrientEpsilon)
                return 0f;
            return (float)det;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool IsInsideTriangle(float2 pt, float2 v1, float2 v2, float2 v3)
        {
            if (!math.all(math.isfinite(pt)) ||
                !math.all(math.isfinite(v1)) ||
                !math.all(math.isfinite(v2)) ||
                !math.all(math.isfinite(v3)))
                return false;

            double d1 = ((double)v1.y - pt.y) * ((double)v2.x - v1.x) - ((double)v1.x - pt.x) * ((double)v2.y - v1.y);
            double d2 = ((double)v2.y - pt.y) * ((double)v3.x - v2.x) - ((double)v2.x - pt.x) * ((double)v3.y - v2.y);
            double d3 = ((double)v3.y - pt.y) * ((double)v1.x - v3.x) - ((double)v3.x - pt.x) * ((double)v1.y - v3.y);

            if (math.abs(d1) < k_OrientEpsilon) d1 = 0.0;
            if (math.abs(d2) < k_OrientEpsilon) d2 = 0.0;
            if (math.abs(d3) < k_OrientEpsilon) d3 = 0.0;

            if (d1 == 0.0 && d2 == 0.0 && d3 == 0.0)
            {
                // Degenerate collinear triangle: check segment AABB containment.
                float2 minB = math.min(v1, math.min(v2, v3));
                float2 maxB = math.max(v1, math.max(v2, v3));
                return pt.x >= minB.x && pt.x <= maxB.x && pt.y >= minB.y && pt.y <= maxB.y;
            }

            bool hasNeg = (d1 < 0.0) || (d2 < 0.0) || (d3 < 0.0);
            bool hasPos = (d1 > 0.0) || (d2 > 0.0) || (d3 > 0.0);
            return !(hasNeg && hasPos);
        }

        public static float4 ConvexQuad(
            Allocator allocator,
            NativeArray<float2> points,
            NativeArray<int2> edges,
            ref NativeArray<float2> outVertices,
            ref int outVertexCount,
            ref NativeArray<int> outIndices,
            ref int outIndexCount,
            ref NativeArray<int2> outEdges,
            ref int outEdgeCount)
        {
            outVertexCount = 0;
            outIndexCount = 0;
            outEdgeCount = 0;

            int pointCount = points.IsCreated ? points.Length : 0;
            if (pointCount < 3 || pointCount >= 65536)
                return float4.zero;

            float2 first = points[0];
            if (!math.all(math.isfinite(first)))
                return float4.zero;

            float2 minP = first;
            float2 maxP = first;
            for (int i = 1; i < pointCount; i++)
            {
                float2 p = points[i];
                if (!math.all(math.isfinite(p)))
                    return float4.zero;
                minP = math.min(minP, p);
                maxP = math.max(maxP, p);
            }

            float2 size = maxP - minP;
            float2 center = 0.5f * (minP + maxP);
            float bowX = math.max(size.x * 0.01f, 1e-4f);
            float bowY = math.max(size.y * 0.01f, 1e-4f);

            if (outVertices.Length < 8 || outIndices.Length < 18)
                return float4.zero;

            outVertices[0] = new float2(minP.x, minP.y);
            outVertices[1] = new float2(center.x, minP.y - bowY);
            outVertices[2] = new float2(maxP.x, minP.y);
            outVertices[3] = new float2(maxP.x + bowX, center.y);
            outVertices[4] = new float2(maxP.x, maxP.y);
            outVertices[5] = new float2(center.x, maxP.y + bowY);
            outVertices[6] = new float2(minP.x, maxP.y);
            outVertices[7] = new float2(minP.x - bowX, center.y);

            int idx = 0;
            for (int i = 1; i < 7; i++)
            {
                outIndices[idx++] = 0;
                outIndices[idx++] = i;
                outIndices[idx++] = i + 1;
            }

            outVertexCount = 8;
            outIndexCount = 18;
            outEdgeCount = 0;
            return float4.zero;
        }

        public static float4 Tessellate(
            Allocator allocator,
            in NativeArray<float2> points,
            in NativeArray<int2> edges,
            ref NativeArray<float2> outVertices,
            out int outVertexCount,
            ref NativeArray<int> outIndices,
            out int outIndexCount,
            ref NativeArray<int2> outEdges,
            out int outEdgeCount,
            bool runPlanarGraph)
        {
            outVertexCount = 0;
            outIndexCount = 0;
            outEdgeCount = 0;

            int pointCount = points.IsCreated ? points.Length : 0;
            int edgeCount = edges.IsCreated ? edges.Length : 0;
            if (pointCount < 3 || pointCount >= 65536)
                return float4.zero;

            if (runPlanarGraph)
            {
                if (edgeCount == 0)
                {
                    for (int i = 0; i < pointCount; i++)
                    {
                        if (!math.all(math.isfinite(points[i])))
                            return float4.zero;
                    }
                    int copyCount = math.min(pointCount, outVertices.Length);
                    Copy(points, outVertices, copyCount);
                    outVertexCount = copyCount;
                    outIndexCount = 0;
                    outEdgeCount = 0;
                    return float4.zero;
                }

                int initV = math.min(math.max(pointCount * 2, 64), 65535);
                int initE = math.min(math.max(edgeCount * 2, 64), 262144);
                var pgVerts = new Array<float2>(initV, 65535, allocator, NativeArrayOptions.UninitializedMemory);
                var pgEdges = new Array<int2>(initE, 262144, allocator, NativeArrayOptions.UninitializedMemory);
                var tess = default(Tessellator);
                try
                {
                    if (!PlanarGraph.Validate(
                        allocator, in points, pointCount, in edges, edgeCount,
                        ref pgVerts, out int pgVC, ref pgEdges, out int pgEC))
                    {
                        return float4.zero;
                    }

                    if (pgEC == 0)
                    {
                        int copyCount = math.min(pgVC, outVertices.Length);
                        Copy(pgVerts.m_Array, outVertices, copyCount);
                        outVertexCount = copyCount;
                        return float4.zero;
                    }

                    if (!tess.Initialize(allocator, in pgVerts.m_Array, pgVC))
                        return float4.zero;

                    tess.ApplyConstraints(in pgEdges.m_Array, pgEC);
                    tess.ClassifyInteriorTriangles();
                    tess.ExtractOutput(ref outVertices, out outVertexCount, ref outIndices, out outIndexCount, ref outEdges, out outEdgeCount, requireConstrained: true);
                    return float4.zero;
                }
                finally
                {
                    tess.Dispose();
                    pgVerts.Dispose();
                    pgEdges.Dispose();
                }
            }
            else
            {
                var tess = default(Tessellator);
                try
                {
                    if (!tess.Initialize(allocator, in points, pointCount))
                        return float4.zero;

                    bool hasConstraints = edgeCount > 0;
                    if (hasConstraints)
                    {
                        tess.ApplyConstraints(in edges, edgeCount);
                        tess.ClassifyInteriorTriangles();
                    }
                    tess.ExtractOutput(ref outVertices, out outVertexCount, ref outIndices, out outIndexCount, ref outEdges, out outEdgeCount, requireConstrained: hasConstraints);
                    return float4.zero;
                }
                finally
                {
                    tess.Dispose();
                }
            }
        }

        public static float4 Subdivide(
            Allocator allocator,
            NativeArray<float2> points,
            NativeArray<int2> edges,
            ref NativeArray<float2> outVertices,
            ref int outVertexCount,
            ref NativeArray<int> outIndices,
            ref int outIndexCount,
            ref NativeArray<int2> outEdges,
            ref int outEdgeCount,
            float areaFactor,
            float targetArea,
            int refineIterations,
            int smoothenIterations)
        {
            outVertexCount = 0;
            outIndexCount = 0;
            outEdgeCount = 0;

            int pointCount = points.IsCreated ? points.Length : 0;
            int edgeCount = edges.IsCreated ? edges.Length : 0;
            if (pointCount < 3 || pointCount >= 65536 || edgeCount == 0)
                return float4.zero;

            int initV = math.min(math.max(pointCount * 2, 64), 65535);
            int initE = math.min(math.max(edgeCount * 2, 64), 262144);
            var pgVerts = new Array<float2>(initV, 65535, allocator, NativeArrayOptions.UninitializedMemory);
            var pgEdges = new Array<int2>(initE, 262144, allocator, NativeArrayOptions.UninitializedMemory);
            var tess = default(Tessellator);

            try
            {
                if (!PlanarGraph.Validate(
                    allocator, in points, pointCount, in edges, edgeCount,
                    ref pgVerts, out int pgVC, ref pgEdges, out int pgEC))
                {
                    return float4.zero;
                }

                if (pgEC == 0)
                    return float4.zero;

                int maxExtraVerts = (areaFactor != 0f || targetArea != 0f)
                    ? math.min(math.max(outVertices.Length - pgVC, 256), 4096)
                    : 0;

                if (!tess.Initialize(allocator, in pgVerts.m_Array, pgVC, maxExtraVerts))
                    return float4.zero;

                tess.ApplyConstraints(in pgEdges.m_Array, pgEC);
                tess.ClassifyInteriorTriangles();

                double totalArea = 0.0;
                Tessellator.Tri* tris = (Tessellator.Tri*)tess.m_Tris.UnsafePtr;
                for (int t = 0; t < tess.m_TriCount; t++)
                {
                    if (!tess.IsInteriorTriangle(t)) continue;
                    Tessellator.Tri ct = tris[t];
                    totalArea += 0.5 * math.abs(Tessellator.Cross2D(tess.m_Verts[ct.V0], tess.m_Verts[ct.V1], tess.m_Verts[ct.V2]));
                }

                if (totalArea <= 1e-12)
                    return float4.zero;

                float retX = 0f;
                float retY = 0f;

                if (areaFactor != 0f || targetArea != 0f)
                {
                    double maxArea;
                    float effAreaFactor;
                    if (targetArea > 0f)
                    {
                        maxArea = targetArea;
                        effAreaFactor = (float)math.clamp(maxArea / totalArea, 0.001, 1.0);
                    }
                    else
                    {
                        effAreaFactor = math.clamp(math.abs(areaFactor), 0.001f, 1.0f);
                        maxArea = totalArea * effAreaFactor;
                    }

                    int refIters = refineIterations > 0 ? math.min(refineIterations, 48) : 0;
                    if (refIters > 0)
                    {
                        bool refined = Refinery.Refine(ref tess, maxArea, refIters, outVertices.Length, out int inserted);
                        if (refined && inserted > 0)
                        {
                            retX = effAreaFactor;
                        }
                    }

                    if (smoothenIterations > 0)
                    {
                        int smoothed = Smoothen.Run(ref tess, smoothenIterations);
                        if (smoothed > 0)
                            retY = smoothed;
                    }
                }

                tess.ExtractOutput(ref outVertices, out outVertexCount, ref outIndices, out outIndexCount, ref outEdges, out outEdgeCount, requireConstrained: true);
                return new float4(retX, retY, 0f, 0f);
            }
            finally
            {
                tess.Dispose();
                pgVerts.Dispose();
                pgEdges.Dispose();
            }
        }
    }
}
