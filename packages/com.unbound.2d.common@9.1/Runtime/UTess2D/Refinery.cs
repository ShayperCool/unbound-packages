using System;
using Unity.Collections;
using Unity.Mathematics;

namespace UnityEngine.U2D.Common.UTess
{
    /// <summary>
    /// Adaptive area-driven Delaunay refinement (Ruppert-style Steiner insertion)
    /// operating directly on the live Constrained Delaunay Triangulation.
    /// Zero managed allocations.
    /// </summary>
    internal unsafe struct Refinery
    {
        internal static bool Refine(
            ref Tessellator tess,
            double maxArea,
            int maxIterations,
            int maxVertices,
            out int insertedVertices)
        {
            insertedVertices = 0;
            if (maxArea <= 1e-10 || maxIterations <= 0)
                return false;

            int clampedIter = math.clamp(maxIterations, 1, 48);
            int vertCap = math.min(maxVertices + Tessellator.k_SuperOffset, tess.m_Verts.MaxSize);
            int avail = vertCap - tess.m_VertexCount;
            if (avail <= 0)
                return false;

            int maxInsertions = math.min(clampedIter * 64, avail);
            double minSegLenSq = tess.m_Scale * tess.m_Scale * 1e-8;
            bool anyInserted = false;

            // Maintain compact list of constrained edges (updated when split) to avoid scanning all triangles per check.
            var conEdges = new Array<int2>(64, 65536, tess.m_Allocator, NativeArrayOptions.UninitializedMemory);
            try
            {
                int conCount = CollectConstrainedEdges(ref tess, ref conEdges);

                for (int iter = 0; iter < maxInsertions; iter++)
                {
                    if (tess.m_VertexCount >= vertCap)
                        break;

                    Tessellator.Tri* tris = (Tessellator.Tri*)tess.m_Tris.UnsafePtr;
                    int worstTri = -1;
                    double worstArea = maxArea;

                    for (int t = 0; t < tess.m_TriCount; t++)
                    {
                        if (!tess.IsInteriorTriangle(t))
                            continue;

                        Tessellator.Tri ct = tris[t];
                        double2 a = tess.m_Verts[ct.V0];
                        double2 b = tess.m_Verts[ct.V1];
                        double2 c = tess.m_Verts[ct.V2];
                        double area = 0.5 * math.abs(Tessellator.Cross2D(a, b, c));
                        if (area > worstArea)
                        {
                            worstArea = area;
                            worstTri = t;
                        }
                    }

                    if (worstTri < 0)
                        break;

                    Tessellator.Tri wt = tris[worstTri];
                    double2 p0 = tess.m_Verts[wt.V0];
                    double2 p1 = tess.m_Verts[wt.V1];
                    double2 p2 = tess.m_Verts[wt.V2];

                    double2 steiner = ComputeCircumcenterOrCentroid(p0, p1, p2);
                    int encIdx = FindEncroachedConstrainedEdge(ref tess, ref conEdges, conCount, steiner, minSegLenSq, out double2 midPoint);
                    bool inserted = false;
                    int newV = -1;

                    if (encIdx >= 0)
                    {
                        inserted = tess.InsertSteinerPoint(midPoint, out newV);
                        if (inserted && newV >= 0)
                        {
                            // Split constrained edge [encIdx] into (a, newV) and (newV, b).
                            int2 oldE = conEdges[encIdx];
                            conEdges[encIdx] = new int2(oldE.x, newV);
                            if (conCount < conEdges.MaxSize)
                                conEdges[conCount++] = new int2(newV, oldE.y);
                        }
                    }
                    else
                    {
                        int loc = tess.LocateTriangle(steiner, out _);
                        if (loc >= 0 && tess.IsInteriorTriangle(loc))
                        {
                            inserted = tess.InsertSteinerPoint(steiner, out newV);
                        }
                        else
                        {
                            double2 centroid = (p0 + p1 + p2) * (1.0 / 3.0);
                            inserted = tess.InsertSteinerPoint(centroid, out newV);
                        }
                    }

                    if (!inserted)
                    {
                        double2 centroid = (p0 + p1 + p2) * (1.0 / 3.0);
                        if (!tess.InsertSteinerPoint(centroid, out newV))
                            break;
                    }

                    insertedVertices++;
                    anyInserted = true;

                    // Zero-alloc 0-1 BFS interior classification using tess.m_BfsDeque.
                    tess.ClassifyInteriorTriangles();
                }

                return anyInserted;
            }
            finally
            {
                conEdges.Dispose();
            }
        }

        private static int CollectConstrainedEdges(ref Tessellator tess, ref Array<int2> conEdges)
        {
            int count = 0;
            Tessellator.Tri* tris = (Tessellator.Tri*)tess.m_Tris.UnsafePtr;
            for (int t = 0; t < tess.m_TriCount; t++)
            {
                if (!tess.IsInteriorTriangle(t))
                    continue;
                Tessellator.Tri ct = tris[t];
                if (ct.CMask == 0)
                    continue;
                for (int k = 0; k < 3; k++)
                {
                    if (!ct.IsConstrained(k))
                        continue;
                    int nb = ct.GetN(k);
                    if (nb >= 0 && nb < t && tess.IsInteriorTriangle(nb))
                        continue;
                    if (count < conEdges.MaxSize)
                        conEdges[count++] = new int2(ct.GetV((k + 1) % 3), ct.GetV((k + 2) % 3));
                }
            }
            return count;
        }

        private static double2 ComputeCircumcenterOrCentroid(double2 a, double2 b, double2 c)
        {
            double ax = a.x, ay = a.y;
            double bx = b.x, by = b.y;
            double cx = c.x, cy = c.y;
            double d = 2.0 * (ax * (by - cy) + bx * (cy - ay) + cx * (ay - by));
            if (math.abs(d) < 1e-12)
                return (a + b + c) * (1.0 / 3.0);

            double a2 = ax * ax + ay * ay;
            double b2 = bx * bx + by * by;
            double c2 = cx * cx + cy * cy;
            double ux = (a2 * (by - cy) + b2 * (cy - ay) + c2 * (ay - by)) / d;
            double uy = (a2 * (cx - bx) + b2 * (ax - cx) + c2 * (bx - ax)) / d;
            return new double2(ux, uy);
        }

        private static int FindEncroachedConstrainedEdge(
            ref Tessellator tess,
            ref Array<int2> conEdges,
            int conCount,
            double2 pt,
            double minSegLenSq,
            out double2 midPoint)
        {
            midPoint = default;
            int2* edgePtr = (int2*)conEdges.UnsafePtr;
            double2* vertPtr = (double2*)tess.m_Verts.UnsafePtr;

            for (int i = 0; i < conCount; i++)
            {
                int2 e = edgePtr[i];
                double2 a = vertPtr[e.x];
                double2 b = vertPtr[e.y];
                double segLenSq = Tessellator.DistSq(a, b);
                if (segLenSq <= minSegLenSq)
                    continue;

                double dot = (a.x - pt.x) * (b.x - pt.x) + (a.y - pt.y) * (b.y - pt.y);
                if (dot < -segLenSq * 1e-6)
                {
                    midPoint = 0.5 * (a + b);
                    return i;
                }
            }
            return -1;
        }
    }
}
