using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Mathematics;

namespace UnityEngine.U2D.Common.UTess
{
    /// <summary>
    /// Boundary-preserving Laplacian smoothing for interior Steiner vertices.
    /// Uses O(1) incident-triangle fan walking to guarantee non-inverted triangles
    /// and exact mesh area preservation with zero managed allocations.
    /// </summary>
    internal unsafe struct Smoothen
    {
        internal static int Run(ref Tessellator tess, int iterations)
        {
            int clamped = math.clamp(iterations, 0, 256);
            if (clamped <= 0)
                return 0;

            int vCount = tess.m_VertexCount;
            if (vCount <= Tessellator.k_SuperOffset + 3)
                return 0;

            var pinned = new NativeArray<byte>(vCount, tess.m_Allocator, NativeArrayOptions.ClearMemory);
            var sumPos = new NativeArray<double2>(vCount, tess.m_Allocator, NativeArrayOptions.UninitializedMemory);
            var deg = new NativeArray<int>(vCount, tess.m_Allocator, NativeArrayOptions.UninitializedMemory);

            try
            {
                byte* pinPtr = (byte*)NativeArrayUnsafeUtility.GetUnsafePtr(pinned);
                double2* sumPtr = (double2*)NativeArrayUnsafeUtility.GetUnsafePtr(sumPos);
                int* degPtr = (int*)NativeArrayUnsafeUtility.GetUnsafePtr(deg);
                Tessellator.Tri* tris = (Tessellator.Tri*)tess.m_Tris.UnsafePtr;
                int* vTriPtr = (int*)tess.m_VTri.UnsafePtr;

                for (int i = 0; i < Tessellator.k_SuperOffset; i++)
                    pinPtr[i] = 1;

                // Single O(T) pass: pin boundary/constrained vertices and refresh m_VTri hints to valid interior triangles.
                for (int t = 0; t < tess.m_TriCount; t++)
                {
                    if (!tess.IsInteriorTriangle(t))
                        continue;
                    Tessellator.Tri ct = tris[t];
                    vTriPtr[ct.V0] = t;
                    vTriPtr[ct.V1] = t;
                    vTriPtr[ct.V2] = t;

                    for (int k = 0; k < 3; k++)
                    {
                        int nb = ct.GetN(k);
                        if (ct.IsConstrained(k) || nb < 0 || !tess.IsInteriorTriangle(nb))
                        {
                            pinPtr[ct.GetV((k + 1) % 3)] = 1;
                            pinPtr[ct.GetV((k + 2) % 3)] = 1;
                        }
                    }
                }

                int movableCount = 0;
                for (int v = Tessellator.k_SuperOffset; v < vCount; v++)
                {
                    if (pinPtr[v] == 0)
                        movableCount++;
                }

                if (movableCount == 0)
                    return 0;

                double minArea = tess.m_Scale * tess.m_Scale * 1e-12;
                int executed = 0;

                for (int it = 0; it < clamped; it++)
                {
                    for (int v = Tessellator.k_SuperOffset; v < vCount; v++)
                    {
                        sumPtr[v] = double2.zero;
                        degPtr[v] = 0;
                    }

                    double2* vertPtr = (double2*)tess.m_Verts.UnsafePtr;
                    for (int t = 0; t < tess.m_TriCount; t++)
                    {
                        if (!tess.IsInteriorTriangle(t))
                            continue;
                        Tessellator.Tri ct = tris[t];
                        double2 p0 = vertPtr[ct.V0];
                        double2 p1 = vertPtr[ct.V1];
                        double2 p2 = vertPtr[ct.V2];

                        if (pinPtr[ct.V0] == 0) { sumPtr[ct.V0] += p1 + p2; degPtr[ct.V0] += 2; }
                        if (pinPtr[ct.V1] == 0) { sumPtr[ct.V1] += p2 + p0; degPtr[ct.V1] += 2; }
                        if (pinPtr[ct.V2] == 0) { sumPtr[ct.V2] += p0 + p1; degPtr[ct.V2] += 2; }
                    }

                    bool anyMoved = false;
                    for (int v = Tessellator.k_SuperOffset; v < vCount; v++)
                    {
                        if (pinPtr[v] != 0 || degPtr[v] <= 0)
                            continue;

                        double2 oldPos = vertPtr[v];
                        double2 target = sumPtr[v] / degPtr[v];
                        double2 candidate = 0.5 * (oldPos + target);

                        if (IsMoveValidFan(ref tess, tris, vertPtr, vTriPtr[v], v, candidate, minArea))
                        {
                            vertPtr[v] = candidate;
                            anyMoved = true;
                        }
                    }

                    executed++;
                    if (!anyMoved)
                        break;
                }

                if (executed > 0)
                    tess.LegalizeAllUnconstrained();

                return executed;
            }
            finally
            {
                pinned.Dispose();
                sumPos.Dispose();
                deg.Dispose();
            }
        }

        /// <summary>
        /// Walks the O(deg(v)) incident triangle fan around interior vertex v to verify
        /// every incident triangle stays strictly CCW at candidate position.
        /// </summary>
        private static bool IsMoveValidFan(
            ref Tessellator tess,
            Tessellator.Tri* tris,
            double2* verts,
            int startTri,
            int v,
            double2 candidate,
            double minArea)
        {
            if (startTri < 0 || startTri >= tess.m_TriCount || tris[startTri].Alive == 0)
                return false;

            // Interior unpinned vertex has a full closed fan of interior triangles.
            // Walk both directions in case any topology anomaly breaks the cycle.
            for (int dir = 0; dir < 2; dir++)
            {
                int cur = startTri;
                int steps = 0;
                bool closed = false;

                while (cur >= 0 && steps++ < 512)
                {
                    Tessellator.Tri ct = tris[cur];
                    int vk = ct.V0 == v ? 0 : (ct.V1 == v ? 1 : (ct.V2 == v ? 2 : -1));
                    if (vk < 0)
                        return false;

                    int vNext = ct.GetV((vk + 1) % 3);
                    int vPrev = ct.GetV((vk + 2) % 3);
                    if (Tessellator.Cross2D(candidate, verts[vNext], verts[vPrev]) <= minArea)
                        return false;

                    int nextTri = (dir == 0) ? ct.GetN((vk + 1) % 3) : ct.GetN((vk + 2) % 3);
                    if (nextTri == startTri)
                    {
                        closed = true;
                        break;
                    }
                    cur = nextTri;
                }

                if (closed)
                    return true;
            }
            return true;
        }
    }
}
