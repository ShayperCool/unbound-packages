using Unity.Collections;
using Unity.Mathematics;
using UnityEngine.U2D.Common.UTess;

namespace UnityEngine.U2D
{
    /// <summary>
    /// Clean-room unmanaged fallback polygon triangulator supporting self-intersecting
    /// contours (via planar graph intersection splitting) and fast reflex-indexed
    /// ear clipping for simple polygons. Zero GC allocations; Burst-compatible.
    /// </summary>
    internal static class PlanarTessellator
    {
        private const float k_Epsilon = 1e-6f;

        private static float Cross2D(float2 a, float2 b, float2 c)
        {
            return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        }

        private static bool PointInTriangle(float2 p, float2 a, float2 b, float2 c)
        {
            float c1 = Cross2D(a, b, p);
            float c2 = Cross2D(b, c, p);
            float c3 = Cross2D(c, a, p);
            return c1 >= -k_Epsilon && c2 >= -k_Epsilon && c3 >= -k_Epsilon;
        }

        private static bool SegmentsProperlyIntersect(float2 a1, float2 a2, float2 b1, float2 b2)
        {
            float d1 = Cross2D(a1, a2, b1);
            float d2 = Cross2D(a1, a2, b2);
            float d3 = Cross2D(b1, b2, a1);
            float d4 = Cross2D(b1, b2, a2);
            return ((d1 > k_Epsilon && d2 < -k_Epsilon) || (d1 < -k_Epsilon && d2 > k_Epsilon)) &&
                   ((d3 > k_Epsilon && d4 < -k_Epsilon) || (d3 < -k_Epsilon && d4 > k_Epsilon));
        }

        private static bool HasSelfIntersection(in NativeArray<float2> contour, int count)
        {
            // Fast AABB-rejected check; skip for huge contours where planar graph handles directly
            if (count > 512)
                return true;

            for (int i = 0; i < count; i++)
            {
                float2 a1 = contour[i];
                float2 a2 = contour[(i + 1) % count];
                float2 aMin = math.min(a1, a2);
                float2 aMax = math.max(a1, a2);

                for (int j = i + 2; j < count; j++)
                {
                    if (i == 0 && j == count - 1)
                        continue;

                    float2 b1 = contour[j];
                    float2 b2 = contour[(j + 1) % count];
                    if (math.max(b1.x, b2.x) < aMin.x || math.min(b1.x, b2.x) > aMax.x ||
                        math.max(b1.y, b2.y) < aMin.y || math.min(b1.y, b2.y) > aMax.y)
                        continue;

                    if (SegmentsProperlyIntersect(a1, a2, b1, b2))
                        return true;
                }
            }

            return false;
        }

        internal static bool TriangulatePolygon(
            in NativeArray<float2> contour,
            int contourCount,
            ref NativeArray<float2> outVertices,
            out int outVertexCount,
            ref NativeArray<int> outIndices,
            out int outIndexCount)
        {
            outVertexCount = 0;
            outIndexCount = 0;

            if (contourCount < 3 || contourCount > outVertices.Length)
                return false;

            // Compute signed area; handle self-intersecting / figure-8 contours via planar graph tessellation
            double signedArea2 = 0.0;
            for (int i = 0; i < contourCount; i++)
            {
                float2 p0 = contour[i];
                float2 p1 = contour[(i + 1) % contourCount];
                signedArea2 += (double)p0.x * p1.y - (double)p1.x * p0.y;
            }

            if (math.abs(signedArea2) < 1e-8 || HasSelfIntersection(in contour, contourCount))
            {
                var pts = new NativeArray<float2>(contourCount, Allocator.Temp);
                var edges = new NativeArray<int2>(contourCount, Allocator.Temp);
                var dummyEdges = new NativeArray<int2>(math.max(contourCount * 4, 64), Allocator.Temp);
                try
                {
                    for (int i = 0; i < contourCount; i++)
                    {
                        pts[i] = contour[i];
                        edges[i] = new int2(i, (i + 1) % contourCount);
                    }

                    UnityEngine.U2D.Common.UTess.ModuleHandle.Tessellate(
                        Allocator.Temp,
                        in pts,
                        in edges,
                        ref outVertices,
                        out outVertexCount,
                        ref outIndices,
                        out outIndexCount,
                        ref dummyEdges,
                        out _,
                        runPlanarGraph: true);

                    if (outVertexCount >= 3 && outIndexCount >= 3)
                        return true;
                }
                finally
                {
                    pts.Dispose();
                    edges.Dispose();
                    dummyEdges.Dispose();
                }

                if (math.abs(signedArea2) < 1e-10)
                    return false;
            }

            bool isCCW = signedArea2 > 0.0;
            for (int i = 0; i < contourCount; i++)
                outVertices[i] = contour[i];
            outVertexCount = contourCount;

            var ring = new NativeArray<int>(contourCount, Allocator.Temp);
            var reflexList = new NativeArray<int>(contourCount, Allocator.Temp);
            try
            {
                if (isCCW)
                {
                    for (int i = 0; i < contourCount; i++)
                        ring[i] = i;
                }
                else
                {
                    for (int i = 0; i < contourCount; i++)
                        ring[i] = contourCount - 1 - i;
                }

                int remaining = contourCount;
                int maxIndices = outIndices.Length;
                int guard = contourCount * 2 + 16;

                // Collect initial reflex vertices so convex polygons run in O(N)
                int reflexCount = 0;
                for (int i = 0; i < remaining; i++)
                {
                    int iPrev = ring[(i - 1 + remaining) % remaining];
                    int iCurr = ring[i];
                    int iNext = ring[(i + 1) % remaining];
                    if (Cross2D(outVertices[iPrev], outVertices[iCurr], outVertices[iNext]) <= k_Epsilon)
                        reflexList[reflexCount++] = iCurr;
                }

                // Fast O(N) fan for strictly convex polygons (0 reflex vertices)
                if (reflexCount == 0)
                {
                    int root = ring[0];
                    for (int i = 1; i < remaining - 1 && outIndexCount + 3 <= maxIndices; i++)
                    {
                        outIndices[outIndexCount++] = root;
                        outIndices[outIndexCount++] = ring[i];
                        outIndices[outIndexCount++] = ring[i + 1];
                    }
                    return outIndexCount >= 3;
                }

                int cursor = 0;
                while (remaining > 3 && guard-- > 0)
                {
                    bool earFound = false;
                    for (int step = 0; step < remaining; step++)
                    {
                        int i = (cursor + step) % remaining;
                        int iPrev = ring[(i - 1 + remaining) % remaining];
                        int iCurr = ring[i];
                        int iNext = ring[(i + 1) % remaining];

                        float2 a = outVertices[iPrev];
                        float2 b = outVertices[iCurr];
                        float2 c = outVertices[iNext];

                        if (Cross2D(a, b, c) <= k_Epsilon)
                            continue;

                        // Only reflex vertices can lie inside a convex ear triangle
                        bool hasInside = false;
                        for (int r = 0; r < reflexCount; r++)
                        {
                            int idx = reflexList[r];
                            if (idx == iPrev || idx == iCurr || idx == iNext)
                                continue;
                            if (PointInTriangle(outVertices[idx], a, b, c))
                            {
                                hasInside = true;
                                break;
                            }
                        }

                        if (hasInside)
                            continue;

                        if (outIndexCount + 3 > maxIndices)
                            return outIndexCount > 0;

                        outIndices[outIndexCount++] = iPrev;
                        outIndices[outIndexCount++] = iCurr;
                        outIndices[outIndexCount++] = iNext;

                        for (int k = i; k < remaining - 1; k++)
                            ring[k] = ring[k + 1];
                        remaining--;
                        cursor = remaining > 0 ? (i % remaining) : 0;

                        // Refresh reflex list for the two modified neighbor vertices
                        int nPrevIdx = (i - 1 + remaining) % remaining;
                        int nNextIdx = i % remaining;
                        UpdateReflexMembership(ring, remaining, nPrevIdx, in outVertices, reflexList, ref reflexCount);
                        UpdateReflexMembership(ring, remaining, nNextIdx, in outVertices, reflexList, ref reflexCount);

                        earFound = true;
                        break;
                    }

                    if (!earFound)
                    {
                        int bestIdx = 0;
                        float bestCross = float.NegativeInfinity;
                        for (int i = 0; i < remaining; i++)
                        {
                            int iPrev = ring[(i - 1 + remaining) % remaining];
                            int iCurr = ring[i];
                            int iNext = ring[(i + 1) % remaining];
                            float cr = Cross2D(outVertices[iPrev], outVertices[iCurr], outVertices[iNext]);
                            if (cr > bestCross)
                            {
                                bestCross = cr;
                                bestIdx = i;
                            }
                        }

                        int pPrev = ring[(bestIdx - 1 + remaining) % remaining];
                        int pCurr = ring[bestIdx];
                        int pNext = ring[(bestIdx + 1) % remaining];
                        if (outIndexCount + 3 <= maxIndices && math.abs(bestCross) > 1e-8f)
                        {
                            outIndices[outIndexCount++] = pPrev;
                            outIndices[outIndexCount++] = pCurr;
                            outIndices[outIndexCount++] = pNext;
                        }
                        RemoveFromReflex(pCurr, reflexList, ref reflexCount);
                        for (int k = bestIdx; k < remaining - 1; k++)
                            ring[k] = ring[k + 1];
                        remaining--;
                        cursor = remaining > 0 ? (bestIdx % remaining) : 0;
                    }
                }

                if (remaining == 3 && outIndexCount + 3 <= maxIndices)
                {
                    outIndices[outIndexCount++] = ring[0];
                    outIndices[outIndexCount++] = ring[1];
                    outIndices[outIndexCount++] = ring[2];
                }

                return outIndexCount >= 3;
            }
            finally
            {
                ring.Dispose();
                reflexList.Dispose();
            }
        }

        private static void RemoveFromReflex(int vertIdx, NativeArray<int> reflexList, ref int reflexCount)
        {
            for (int r = 0; r < reflexCount; r++)
            {
                if (reflexList[r] == vertIdx)
                {
                    reflexList[r] = reflexList[reflexCount - 1];
                    reflexCount--;
                    return;
                }
            }
        }

        private static void UpdateReflexMembership(
            NativeArray<int> ring,
            int remaining,
            int ringPos,
            in NativeArray<float2> verts,
            NativeArray<int> reflexList,
            ref int reflexCount)
        {
            if (remaining < 3)
                return;
            int iPrev = ring[(ringPos - 1 + remaining) % remaining];
            int iCurr = ring[ringPos];
            int iNext = ring[(ringPos + 1) % remaining];
            bool isReflex = Cross2D(verts[iPrev], verts[iCurr], verts[iNext]) <= k_Epsilon;
            if (!isReflex)
                RemoveFromReflex(iCurr, reflexList, ref reflexCount);
        }
    }
}
