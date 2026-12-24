using System;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Mathematics;

namespace UnityEngine.U2D.Common.UTess
{
    /// <summary>
    /// Flat-array 2D Constrained Delaunay Triangulator with incremental Lawson legalization,
    /// Sloan constrained-edge recovery, and 0-1 BFS exterior/hole classification.
    /// Zero managed allocations; all working buffers live in caller-allocator NativeArrays.
    /// </summary>
    internal unsafe struct Tessellator : IDisposable
    {
        internal struct Tri
        {
            public int V0, V1, V2;
            public int N0, N1, N2;
            public byte CMask; // bit k set iff edge opposite Vk is constrained
            public byte Alive;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public int GetV(int k) => k == 0 ? V0 : (k == 1 ? V1 : V2);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public int GetN(int k) => k == 0 ? N0 : (k == 1 ? N1 : N2);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void SetN(int k, int val)
            {
                if (k == 0) N0 = val;
                else if (k == 1) N1 = val;
                else N2 = val;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool IsConstrained(int k) => (CMask & (1 << k)) != 0;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void SetConstrained(int k, bool on)
            {
                if (on) CMask |= (byte)(1 << k);
                else CMask &= (byte)~(1 << k);
            }
        }

        internal struct FlipItem
        {
            public int TriIdx;
            public int EdgeIdx;
        }

        private struct OrderKey
        {
            public double Key;
            public int VertIdx;
        }

        internal Allocator m_Allocator;
        internal Array<double2> m_Verts;
        internal Array<int> m_VTri;
        internal Array<Tri> m_Tris;
        internal Array<FlipItem> m_FlipStack;
        internal Array<int> m_TriDepth;
        internal Array<int> m_BfsDeque;

        internal int m_InputVertexCount;
        internal int m_VertexCount; // includes 3 super-triangle vertices at indices [0, 1, 2]
        internal int m_TriCount;
        internal int m_LastTri;
        internal double m_Scale;
        internal double m_Eps;

        // Super-triangle occupies vertex indices 0, 1, 2; real vertices start at index 3.
        internal const int k_SuperOffset = 3;
        internal const int k_MaxTotalVertices = 65536 + k_SuperOffset;
        private const int k_CrossQueueCap = 65536; // power of two for circular ring indexing

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static double Cross2D(double2 a, double2 b, double2 c)
        {
            return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static double InCircle(double2 a, double2 b, double2 c, double2 d)
        {
            double ax = a.x - d.x, ay = a.y - d.y;
            double bx = b.x - d.x, by = b.y - d.y;
            double cx = c.x - d.x, cy = c.y - d.y;
            double ad2 = ax * ax + ay * ay;
            double bd2 = bx * bx + by * by;
            double cd2 = cx * cx + cy * cy;
            return ad2 * (bx * cy - by * cx)
                 - bd2 * (ax * cy - ay * cx)
                 + cd2 * (ax * by - ay * bx);
        }

        internal bool Initialize(
            Allocator allocator,
            in NativeArray<float2> points,
            int pointCount,
            int maxExtraVertices = 0)
        {
            m_Allocator = allocator;
            m_InputVertexCount = pointCount;
            m_VertexCount = 0;
            m_TriCount = 0;
            m_LastTri = 0;

            if (pointCount < 3 || pointCount >= 65536)
                return false;

            // Pre-validate finiteness before allocating native scratch buffers.
            double minX = double.MaxValue, minY = double.MaxValue;
            double maxX = double.MinValue, maxY = double.MinValue;
            for (int i = 0; i < pointCount; i++)
            {
                float2 p = points[i];
                if (!math.all(math.isfinite(p)))
                    return false;
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.y < minY) minY = p.y;
                if (p.y > maxY) maxY = p.y;
            }

            double dx = maxX - minX;
            double dy = maxY - minY;
            double span = math.max(dx, dy);
            if (span <= 1e-12 || !math.isfinite(span))
                return false;

            int maxVerts = math.min(pointCount + k_SuperOffset + maxExtraVertices + 16, k_MaxTotalVertices);
            int initVerts = math.min(pointCount + k_SuperOffset + math.min(maxExtraVertices, 64), maxVerts);
            int maxTris = math.min(maxVerts * 4 + 32, 262144);
            int initTris = math.min(pointCount * 3 + 32, maxTris);

            m_Verts = new Array<double2>(initVerts, maxVerts, allocator, NativeArrayOptions.UninitializedMemory);
            m_VTri = new Array<int>(initVerts, maxVerts, allocator, NativeArrayOptions.UninitializedMemory);
            m_Tris = new Array<Tri>(initTris, maxTris, allocator, NativeArrayOptions.UninitializedMemory);
            m_FlipStack = new Array<FlipItem>(math.min(initTris, 512), maxTris, allocator, NativeArrayOptions.UninitializedMemory);
            m_TriDepth = new Array<int>(initTris, maxTris, allocator, NativeArrayOptions.UninitializedMemory);
            m_BfsDeque = new Array<int>(math.max(initTris * 2, 64), maxTris * 2 + 16, allocator, NativeArrayOptions.UninitializedMemory);

            for (int i = 0; i < pointCount; i++)
            {
                float2 p = points[i];
                m_Verts[k_SuperOffset + i] = new double2(p.x, p.y);
                m_VTri[k_SuperOffset + i] = -1;
            }

            m_Scale = span;
            m_Eps = span * 1e-11;

            double cx = 0.5 * (minX + maxX);
            double cy = 0.5 * (minY + maxY);
            double R = span * 32.0;

            // CCW super-triangle strictly enclosing all input points.
            m_Verts[0] = new double2(cx - 2.0 * R, cy - R);
            m_Verts[1] = new double2(cx + 2.0 * R, cy - R);
            m_Verts[2] = new double2(cx, cy + 2.5 * R);
            m_VTri[0] = 0;
            m_VTri[1] = 0;
            m_VTri[2] = 0;

            m_VertexCount = k_SuperOffset + pointCount;

            m_Tris[0] = new Tri
            {
                V0 = 0, V1 = 1, V2 = 2,
                N0 = -1, N1 = -1, N2 = -1,
                CMask = 0,
                Alive = 1,
            };
            m_TriCount = 1;
            m_LastTri = 0;

            // Spatially sort input vertices (serpentine grid strips) for O(1) walking.
            var order = new NativeArray<OrderKey>(pointCount, allocator, NativeArrayOptions.UninitializedMemory);
            try
            {
                OrderKey* ordPtr = (OrderKey*)NativeArrayUnsafeUtility.GetUnsafePtr(order);
                int gridN = math.max(1, (int)math.sqrt(pointCount));
                double invDx = dx > 1e-12 ? 1.0 / dx : 0.0;
                double invDy = dy > 1e-12 ? 1.0 / dy : 0.0;
                for (int i = 0; i < pointCount; i++)
                {
                    double2 p = m_Verts[k_SuperOffset + i];
                    int row = math.clamp((int)((p.y - minY) * invDy * gridN), 0, gridN - 1);
                    double col = (p.x - minX) * invDx;
                    if ((row & 1) == 1) col = 1.0 - col;
                    ordPtr[i] = new OrderKey { Key = row + col, VertIdx = k_SuperOffset + i };
                }
                SortOrderKeys(ordPtr, 0, pointCount - 1);

                for (int i = 0; i < pointCount; i++)
                {
                    InsertVertex(ordPtr[i].VertIdx, out _);
                }
            }
            finally
            {
                order.Dispose();
            }

            return true;
        }

        internal bool InsertSteinerPoint(double2 pos, out int newVertexIdx)
        {
            newVertexIdx = -1;
            if (!math.all(math.isfinite(pos)) || m_VertexCount >= m_Verts.MaxSize)
                return false;

            int vIdx = m_VertexCount;
            m_Verts[vIdx] = pos;
            m_VTri[vIdx] = -1;
            m_VertexCount++;

            if (!InsertVertex(vIdx, out bool duplicate) || duplicate)
            {
                m_VertexCount--;
                return false;
            }

            newVertexIdx = vIdx;
            return true;
        }

        internal bool InsertVertex(int vIdx, out bool wasDuplicate)
        {
            wasDuplicate = false;
            double2 p = m_Verts[vIdx];

            int tIdx = LocateTriangle(p, out int onEdge);
            if (tIdx < 0)
                return false;

            Tri* tris = (Tri*)m_Tris.UnsafePtr;
            Tri t = tris[tIdx];

            double dupEpsSq = m_Scale * m_Scale * 1e-14;
            if (DistSq(p, m_Verts[t.V0]) <= dupEpsSq ||
                DistSq(p, m_Verts[t.V1]) <= dupEpsSq ||
                DistSq(p, m_Verts[t.V2]) <= dupEpsSq)
            {
                wasDuplicate = true;
                return true;
            }

            int stackTop = 0;

            if (onEdge < 0)
            {
                if (m_TriCount + 2 > m_Tris.MaxSize)
                    return false;

                int t0 = tIdx;
                int t1 = m_TriCount++;
                int t2 = m_TriCount++;

                m_Tris[t2] = default;
                tris = (Tri*)m_Tris.UnsafePtr;

                int a = t.V0, b = t.V1, c = t.V2;
                int nA = t.N0, nB = t.N1, nC = t.N2;
                byte cA = (byte)(t.IsConstrained(0) ? 1 : 0);
                byte cB = (byte)(t.IsConstrained(1) ? 1 : 0);
                byte cC = (byte)(t.IsConstrained(2) ? 1 : 0);

                tris[t0] = new Tri { V0 = vIdx, V1 = b, V2 = c, N0 = nA, N1 = t1, N2 = t2, CMask = cA, Alive = 1 };
                tris[t1] = new Tri { V0 = vIdx, V1 = c, V2 = a, N0 = nB, N1 = t2, N2 = t0, CMask = cB, Alive = 1 };
                tris[t2] = new Tri { V0 = vIdx, V1 = a, V2 = b, N0 = nC, N1 = t0, N2 = t1, CMask = cC, Alive = 1 };

                ReplaceNeighbor(tris, nB, tIdx, t1);
                ReplaceNeighbor(tris, nC, tIdx, t2);

                m_VTri[vIdx] = t0;
                m_VTri[a] = t1;
                m_VTri[b] = t2;
                m_VTri[c] = t0;
                m_LastTri = t0;

                PushFlip(ref stackTop, t0, 0);
                PushFlip(ref stackTop, t1, 0);
                PushFlip(ref stackTop, t2, 0);
            }
            else
            {
                int k = onEdge;
                int k1 = (k + 1) % 3;
                int k2 = (k + 2) % 3;
                int a = t.GetV(k);
                int u = t.GetV(k1);
                int v = t.GetV(k2);
                int nb = t.GetN(k);
                int nU = t.GetN(k1);
                int nV = t.GetN(k2);
                bool wasCon = t.IsConstrained(k);
                byte cU = (byte)(t.IsConstrained(k1) ? 1 : 0);
                byte cV = (byte)(t.IsConstrained(k2) ? 1 : 0);

                if (nb < 0)
                {
                    if (m_TriCount + 1 > m_Tris.MaxSize)
                        return false;
                    int t0 = tIdx;
                    int t1 = m_TriCount++;
                    m_Tris[t1] = default;
                    tris = (Tri*)m_Tris.UnsafePtr;

                    byte cm0 = (byte)(cU | (wasCon ? 4 : 0));
                    byte cm1 = (byte)(cV | (wasCon ? 2 : 0));
                    tris[t0] = new Tri { V0 = vIdx, V1 = v, V2 = a, N0 = nU, N1 = t1, N2 = -1, CMask = cm0, Alive = 1 };
                    tris[t1] = new Tri { V0 = vIdx, V1 = a, V2 = u, N0 = nV, N1 = -1, N2 = t0, CMask = cm1, Alive = 1 };
                    ReplaceNeighbor(tris, nV, tIdx, t1);

                    m_VTri[vIdx] = t0;
                    m_VTri[a] = t0;
                    m_VTri[v] = t0;
                    m_VTri[u] = t1;
                    m_LastTri = t0;

                    PushFlip(ref stackTop, t0, 0);
                    PushFlip(ref stackTop, t1, 0);
                }
                else
                {
                    if (m_TriCount + 2 > m_Tris.MaxSize)
                        return false;

                    Tri nt = tris[nb];
                    int nk = FindNeighborSlot(nt, tIdx);
                    if (nk < 0)
                        return false;
                    int nk1 = (nk + 1) % 3;
                    int nk2 = (nk + 2) % 3;
                    int d = nt.GetV(nk);
                    int nNU = nt.GetN(nk1);
                    int nNV = nt.GetN(nk2);
                    byte cNU = (byte)(nt.IsConstrained(nk1) ? 1 : 0);
                    byte cNV = (byte)(nt.IsConstrained(nk2) ? 1 : 0);

                    int t0 = tIdx;
                    int t1 = m_TriCount++;
                    int t2 = nb;
                    int t3 = m_TriCount++;
                    m_Tris[t3] = default;
                    tris = (Tri*)m_Tris.UnsafePtr;

                    byte cm0 = (byte)(cU | (wasCon ? 4 : 0));
                    byte cm1 = (byte)(cV | (wasCon ? 2 : 0));
                    byte cm2 = (byte)(cNU | (wasCon ? 4 : 0));
                    byte cm3 = (byte)(cNV | (wasCon ? 2 : 0));

                    tris[t0] = new Tri { V0 = vIdx, V1 = v, V2 = a, N0 = nU, N1 = t1, N2 = t3, CMask = cm0, Alive = 1 };
                    tris[t1] = new Tri { V0 = vIdx, V1 = a, V2 = u, N0 = nV, N1 = t2, N2 = t0, CMask = cm1, Alive = 1 };
                    tris[t2] = new Tri { V0 = vIdx, V1 = u, V2 = d, N0 = nNU, N1 = t3, N2 = t1, CMask = cm2, Alive = 1 };
                    tris[t3] = new Tri { V0 = vIdx, V1 = d, V2 = v, N0 = nNV, N1 = t0, N2 = t2, CMask = cm3, Alive = 1 };

                    ReplaceNeighbor(tris, nV, tIdx, t1);
                    ReplaceNeighbor(tris, nNV, nb, t3);

                    m_VTri[vIdx] = t0;
                    m_VTri[a] = t0;
                    m_VTri[v] = t0;
                    m_VTri[u] = t1;
                    m_VTri[d] = t2;
                    m_LastTri = t0;

                    PushFlip(ref stackTop, t0, 0);
                    PushFlip(ref stackTop, t1, 0);
                    PushFlip(ref stackTop, t2, 0);
                    PushFlip(ref stackTop, t3, 0);
                }
            }

            LegalizeStack(ref stackTop);
            return true;
        }

        internal void LegalizeAllUnconstrained()
        {
            int stackTop = 0;
            Tri* tris = (Tri*)m_Tris.UnsafePtr;
            for (int t = 0; t < m_TriCount; t++)
            {
                if (tris[t].Alive == 0) continue;
                for (int k = 0; k < 3; k++)
                {
                    int nb = tris[t].GetN(k);
                    if (nb > t && !tris[t].IsConstrained(k))
                        PushFlip(ref stackTop, t, k);
                }
            }
            LegalizeStack(ref stackTop);
        }

        private void LegalizeStack(ref int stackTop)
        {
            int maxFlips = math.max(m_TriCount * 16, 256);
            int flips = 0;

            while (stackTop > 0 && flips < maxFlips)
            {
                FlipItem item = m_FlipStack[--stackTop];
                int tIdx = item.TriIdx;
                int k = item.EdgeIdx;

                Tri* tris = (Tri*)m_Tris.UnsafePtr;
                if (tIdx < 0 || tIdx >= m_TriCount || tris[tIdx].Alive == 0)
                    continue;
                if (tris[tIdx].IsConstrained(k))
                    continue;

                int nb = tris[tIdx].GetN(k);
                if (nb < 0 || tris[nb].Alive == 0)
                    continue;

                int k1 = (k + 1) % 3;
                int k2 = (k + 2) % 3;
                int a = tris[tIdx].GetV(k);
                int u = tris[tIdx].GetV(k1);
                int v = tris[tIdx].GetV(k2);

                int nk = FindNeighborSlot(tris[nb], tIdx);
                if (nk < 0)
                    continue;
                int d = tris[nb].GetV(nk);

                double2 pa = m_Verts[a];
                double2 pu = m_Verts[u];
                double2 pv = m_Verts[v];
                double2 pd = m_Verts[d];

                double area1 = Cross2D(pa, pu, pd);
                double area2 = Cross2D(pd, pv, pa);
                double minArea = m_Scale * m_Scale * 1e-13;
                if (area1 <= minArea || area2 <= minArea)
                    continue;

                double ic = InCircle(pa, pu, pv, pd);
                double maxLen2 = math.max(DistSq(pa, pd), math.max(DistSq(pu, pd), DistSq(pv, pd)));
                double tol = maxLen2 * maxLen2 * 1e-11;
                if (ic <= tol)
                    continue;

                FlipEdge(tris, tIdx, k, nb, nk);
                flips++;

                PushFlip(ref stackTop, tIdx, 0);
                PushFlip(ref stackTop, tIdx, 2);
                PushFlip(ref stackTop, nb, 0);
                PushFlip(ref stackTop, nb, 2);
            }
        }

        private void FlipEdge(Tri* tris, int tIdx, int k, int nb, int nk)
        {
            Tri t = tris[tIdx];
            Tri n = tris[nb];

            int k1 = (k + 1) % 3;
            int k2 = (k + 2) % 3;
            int a = t.GetV(k);
            int u = t.GetV(k1);
            int v = t.GetV(k2);
            int nU = t.GetN(k1);
            int nV = t.GetN(k2);
            bool cU = t.IsConstrained(k1);
            bool cV = t.IsConstrained(k2);

            int nk1 = (nk + 1) % 3;
            int nk2 = (nk + 2) % 3;
            int d = n.GetV(nk);
            int nNU = n.GetN(nk1);
            int nNV = n.GetN(nk2);
            bool cNU = n.IsConstrained(nk1);
            bool cNV = n.IsConstrained(nk2);

            byte cmT = (byte)((cNU ? 1 : 0) | (cV ? 4 : 0));
            byte cmN = (byte)((cU ? 1 : 0) | (cNV ? 4 : 0));

            tris[tIdx] = new Tri { V0 = a, V1 = u, V2 = d, N0 = nNU, N1 = nb, N2 = nV, CMask = cmT, Alive = 1 };
            tris[nb] = new Tri { V0 = d, V1 = v, V2 = a, N0 = nU, N1 = tIdx, N2 = nNV, CMask = cmN, Alive = 1 };

            ReplaceNeighbor(tris, nNU, nb, tIdx);
            ReplaceNeighbor(tris, nU, tIdx, nb);

            m_VTri[a] = tIdx;
            m_VTri[u] = tIdx;
            m_VTri[d] = nb;
            m_VTri[v] = nb;
        }

        internal bool ApplyConstraints(in NativeArray<int2> edges, int edgeCount)
        {
            if (edgeCount <= 0)
                return true;

            var crossQueue = new NativeArray<int2>(k_CrossQueueCap, m_Allocator, NativeArrayOptions.UninitializedMemory);
            var newDiags = new Array<int2>(64, 65536, m_Allocator, NativeArrayOptions.UninitializedMemory);
            var segStack = new Array<int2>(64, 65536, m_Allocator, NativeArrayOptions.UninitializedMemory);

            try
            {
                int2* cqPtr = (int2*)NativeArrayUnsafeUtility.GetUnsafePtr(crossQueue);
                for (int i = 0; i < edgeCount; i++)
                {
                    int2 e = edges[i];
                    if (e.x < 0 || e.x >= m_InputVertexCount || e.y < 0 || e.y >= m_InputVertexCount || e.x == e.y)
                        continue;

                    int segTop = 0;
                    segStack[segTop++] = new int2(e.x + k_SuperOffset, e.y + k_SuperOffset);

                    int guardSub = 0;
                    while (segTop > 0 && guardSub++ < 1024)
                    {
                        int2 seg = segStack[--segTop];
                        RecoverSingleEdge(seg.x, seg.y, cqPtr, ref newDiags, ref segStack, ref segTop);
                    }
                }
                return true;
            }
            finally
            {
                crossQueue.Dispose();
                newDiags.Dispose();
                segStack.Dispose();
            }
        }

        private void RecoverSingleEdge(
            int u,
            int v,
            int2* crossQueue,
            ref Array<int2> newDiags,
            ref Array<int2> segStack,
            ref int segTop)
        {
            if (u == v) return;

            if (TryFindEdge(u, v, out int et, out int ek))
            {
                MarkConstrained(et, ek);
                return;
            }

            double2 pu = m_Verts[u];
            double2 pv = m_Verts[v];
            double segLen = math.sqrt(DistSq(pu, pv));
            if (segLen <= m_Eps)
                return;
            double colTol = segLen * m_Scale * 1e-10;

            Tri* tris = (Tri*)m_Tris.UnsafePtr;
            int startTri = FindStartingTriangleForRay(tris, u, pu, pv, colTol, out int hitVertex);
            if (hitVertex >= 0)
            {
                if (hitVertex == v)
                {
                    if (TryFindEdge(u, v, out int ft, out int fk))
                        MarkConstrained(ft, fk);
                    return;
                }
                if (segTop + 2 <= segStack.MaxSize)
                {
                    segStack[segTop++] = new int2(hitVertex, v);
                    segStack[segTop++] = new int2(u, hitVertex);
                }
                return;
            }
            if (startTri < 0)
                return;

            // Collect crossing edges into circular ring buffer crossQueue[0..k_CrossQueueCap-1].
            const int qMask = k_CrossQueueCap - 1;
            int qHead = 0, qTail = 0, qCount = 0;
            int curTri = startTri;
            int prevTri = -1;
            int walkSteps = 0;
            int maxWalk = m_TriCount + 8;

            while (curTri >= 0 && walkSteps++ < maxWalk)
            {
                Tri ct = tris[curTri];
                if (ct.V0 == v || ct.V1 == v || ct.V2 == v)
                    break;

                int nextTri = -1;
                int exitA = -1, exitB = -1;
                int midVert = -1;
                bool hitExistingConstraint = false;

                for (int k = 0; k < 3; k++)
                {
                    int nb = ct.GetN(k);
                    if (nb == prevTri)
                        continue;

                    int a = ct.GetV((k + 1) % 3);
                    int b = ct.GetV((k + 2) % 3);
                    if (a == u || b == u)
                        continue;

                    double2 pa = m_Verts[a];
                    double2 pb = m_Verts[b];
                    double oa = Cross2D(pu, pv, pa);
                    double ob = Cross2D(pu, pv, pb);

                    if (math.abs(oa) <= colTol && IsBetween(pu, pv, pa))
                    {
                        midVert = a;
                        break;
                    }
                    if (math.abs(ob) <= colTol && IsBetween(pu, pv, pb))
                    {
                        midVert = b;
                        break;
                    }

                    if ((oa < -colTol && ob > colTol) || (oa > colTol && ob < -colTol))
                    {
                        if (ct.IsConstrained(k))
                        {
                            // Never flip an already-constrained edge (e.g. crossing constraints with runPlanarGraph=false).
                            hitExistingConstraint = true;
                            break;
                        }
                        nextTri = nb;
                        exitA = a;
                        exitB = b;
                        break;
                    }
                }

                if (midVert >= 0)
                {
                    if (segTop + 2 <= segStack.MaxSize)
                    {
                        segStack[segTop++] = new int2(midVert, v);
                        segStack[segTop++] = new int2(u, midVert);
                    }
                    return;
                }

                if (hitExistingConstraint || nextTri < 0)
                    return;

                if (qCount >= k_CrossQueueCap - 1)
                    return;

                crossQueue[qTail] = new int2(exitA, exitB);
                qTail = (qTail + 1) & qMask;
                qCount++;
                prevTri = curTri;
                curTri = nextTri;
            }

            // Sloan flip loop using circular buffer & 64-bit iteration bound.
            int newDiagCount = 0;
            long qLenL = qCount;
            long maxSloan = math.clamp(qLenL * qLenL + 64L, 512L, 1_000_000L);
            long sloanGuard = 0;

            while (qCount > 0 && sloanGuard++ < maxSloan)
            {
                int2 ce = crossQueue[qHead];
                qHead = (qHead + 1) & qMask;
                qCount--;

                if (!TryFindEdge(ce.x, ce.y, out int tIdx, out int k))
                    continue;

                tris = (Tri*)m_Tris.UnsafePtr;
                if (tris[tIdx].IsConstrained(k))
                    continue;

                int nb = tris[tIdx].GetN(k);
                if (nb < 0)
                    continue;
                int nk = FindNeighborSlot(tris[nb], tIdx);
                if (nk < 0)
                    continue;

                int a = tris[tIdx].GetV(k);
                int eu = tris[tIdx].GetV((k + 1) % 3);
                int ev = tris[tIdx].GetV((k + 2) % 3);
                int d = tris[nb].GetV(nk);

                double2 pa = m_Verts[a];
                double2 peu = m_Verts[eu];
                double2 pev = m_Verts[ev];
                double2 pd = m_Verts[d];

                double minArea = m_Scale * m_Scale * 1e-13;
                if (Cross2D(pa, peu, pd) <= minArea || Cross2D(pd, pev, pa) <= minArea)
                {
                    if (qCount < k_CrossQueueCap - 1)
                    {
                        crossQueue[qTail] = ce;
                        qTail = (qTail + 1) & qMask;
                        qCount++;
                    }
                    continue;
                }

                FlipEdge(tris, tIdx, k, nb, nk);

                if (SegmentsStrictlyIntersect(pu, pv, pa, pd, colTol))
                {
                    if (qCount < k_CrossQueueCap - 1)
                    {
                        crossQueue[qTail] = new int2(a, d);
                        qTail = (qTail + 1) & qMask;
                        qCount++;
                    }
                }
                else if (newDiagCount < newDiags.MaxSize)
                {
                    newDiags[newDiagCount++] = new int2(a, d);
                }
            }

            if (TryFindEdge(u, v, out int rt, out int rk))
                MarkConstrained(rt, rk);

            // Restore Delaunay property on newly flipped unconstrained diagonals.
            int stackTop = 0;
            for (int i = 0; i < newDiagCount; i++)
            {
                int2 nd = newDiags[i];
                if ((nd.x == u && nd.y == v) || (nd.x == v && nd.y == u))
                    continue;
                if (TryFindEdge(nd.x, nd.y, out int dt, out int dk))
                {
                    if (!m_Tris[dt].IsConstrained(dk))
                        PushFlip(ref stackTop, dt, dk);
                }
            }
            LegalizeStack(ref stackTop);
        }

        private int FindStartingTriangleForRay(Tri* tris, int u, double2 pu, double2 pv, double colTol, out int hitVertex)
        {
            hitVertex = -1;
            int start = m_VTri[u];
            if (start < 0 || start >= m_TriCount || tris[start].Alive == 0)
            {
                start = -1;
                for (int t = 0; t < m_TriCount; t++)
                {
                    if (tris[t].Alive == 0) continue;
                    if (tris[t].V0 == u || tris[t].V1 == u || tris[t].V2 == u)
                    {
                        start = t;
                        m_VTri[u] = t;
                        break;
                    }
                }
                if (start < 0) return -1;
            }

            for (int dir = 0; dir < 2; dir++)
            {
                int cur = start;
                int steps = 0;
                while (cur >= 0 && steps++ < 4096)
                {
                    Tri ct = tris[cur];
                    int uk = ct.V0 == u ? 0 : (ct.V1 == u ? 1 : (ct.V2 == u ? 2 : -1));
                    if (uk < 0) break;

                    int vNext = ct.GetV((uk + 1) % 3);
                    int vPrev = ct.GetV((uk + 2) % 3);
                    double2 pNext = m_Verts[vNext];
                    double2 pPrev = m_Verts[vPrev];

                    double oNext = Cross2D(pu, pv, pNext);
                    double oPrev = Cross2D(pu, pv, pPrev);

                    if (math.abs(oNext) <= colTol && IsBetween(pu, pv, pNext))
                    {
                        hitVertex = vNext;
                        return cur;
                    }
                    if (math.abs(oPrev) <= colTol && IsBetween(pu, pv, pPrev))
                    {
                        hitVertex = vPrev;
                        return cur;
                    }

                    if (oNext < -colTol && oPrev > colTol)
                    {
                        return cur;
                    }

                    cur = (dir == 0) ? ct.GetN((uk + 1) % 3) : ct.GetN((uk + 2) % 3);
                    if (cur == start)
                        break;
                }
            }

            for (int t = 0; t < m_TriCount; t++)
            {
                if (tris[t].Alive == 0) continue;
                Tri ct = tris[t];
                int uk = ct.V0 == u ? 0 : (ct.V1 == u ? 1 : (ct.V2 == u ? 2 : -1));
                if (uk < 0) continue;

                int vNext = ct.GetV((uk + 1) % 3);
                int vPrev = ct.GetV((uk + 2) % 3);
                double2 pNext = m_Verts[vNext];
                double2 pPrev = m_Verts[vPrev];
                double oNext = Cross2D(pu, pv, pNext);
                double oPrev = Cross2D(pu, pv, pPrev);
                if (math.abs(oNext) <= colTol && IsBetween(pu, pv, pNext))
                {
                    hitVertex = vNext;
                    return t;
                }
                if (math.abs(oPrev) <= colTol && IsBetween(pu, pv, pPrev))
                {
                    hitVertex = vPrev;
                    return t;
                }
                if (oNext < -colTol && oPrev > colTol)
                    return t;
            }
            return -1;
        }

        internal bool TryFindEdge(int u, int v, out int triIdx, out int edgeIdx)
        {
            triIdx = -1;
            edgeIdx = -1;
            Tri* tris = (Tri*)m_Tris.UnsafePtr;
            int start = m_VTri[u];
            if (start >= 0 && start < m_TriCount && tris[start].Alive != 0)
            {
                for (int dir = 0; dir < 2; dir++)
                {
                    int cur = start;
                    int steps = 0;
                    while (cur >= 0 && steps++ < 4096)
                    {
                        Tri ct = tris[cur];
                        int uk = ct.V0 == u ? 0 : (ct.V1 == u ? 1 : (ct.V2 == u ? 2 : -1));
                        if (uk < 0) break;

                        int k1 = (uk + 1) % 3;
                        int k2 = (uk + 2) % 3;
                        if (ct.GetV(k1) == v)
                        {
                            triIdx = cur;
                            edgeIdx = k2;
                            return true;
                        }
                        if (ct.GetV(k2) == v)
                        {
                            triIdx = cur;
                            edgeIdx = k1;
                            return true;
                        }

                        cur = (dir == 0) ? ct.GetN(k1) : ct.GetN(k2);
                        if (cur == start) break;
                    }
                }
            }

            for (int t = 0; t < m_TriCount; t++)
            {
                if (tris[t].Alive == 0) continue;
                Tri ct = tris[t];
                for (int k = 0; k < 3; k++)
                {
                    int a = ct.GetV((k + 1) % 3);
                    int b = ct.GetV((k + 2) % 3);
                    if ((a == u && b == v) || (a == v && b == u))
                    {
                        triIdx = t;
                        edgeIdx = k;
                        m_VTri[u] = t;
                        return true;
                    }
                }
            }
            return false;
        }

        private void MarkConstrained(int triIdx, int edgeIdx)
        {
            Tri* tris = (Tri*)m_Tris.UnsafePtr;
            tris[triIdx].SetConstrained(edgeIdx, true);
            int nb = tris[triIdx].GetN(edgeIdx);
            if (nb >= 0)
            {
                int nk = FindNeighborSlot(tris[nb], triIdx);
                if (nk >= 0)
                    tris[nb].SetConstrained(nk, true);
            }
        }

        /// <summary>
        /// Classifies interior vs exterior triangles using 0-1 BFS shortest-path parity
        /// from the super-triangle exterior, reusing m_BfsDeque without per-call allocations.
        /// </summary>
        internal void ClassifyInteriorTriangles()
        {
            int lastT = math.max(m_TriCount - 1, 0);
            m_TriDepth[lastT] = 0;
            int dqCap = math.min(math.max(m_TriCount * 2 + 8, 64), m_BfsDeque.MaxSize);
            m_BfsDeque[dqCap - 1] = 0;

            int* depth = (int*)m_TriDepth.UnsafePtr;
            int* dq = (int*)m_BfsDeque.UnsafePtr;
            Tri* tris = (Tri*)m_Tris.UnsafePtr;

            for (int t = 0; t < m_TriCount; t++)
                depth[t] = int.MaxValue;

            int head = 0, tail = 0;

            for (int t = 0; t < m_TriCount; t++)
            {
                if (tris[t].Alive == 0) continue;
                if (IsSuperTriangle(tris[t]))
                {
                    depth[t] = 0;
                    dq[tail] = t;
                    tail = (tail + 1) % dqCap;
                }
            }

            while (head != tail)
            {
                int cur = dq[head];
                head = (head + 1) % dqCap;
                int curD = depth[cur];
                Tri ct = tris[cur];

                for (int k = 0; k < 3; k++)
                {
                    int nb = ct.GetN(k);
                    if (nb < 0 || tris[nb].Alive == 0) continue;
                    if (IsSuperTriangle(tris[nb])) continue;

                    int w = ct.IsConstrained(k) ? 1 : 0;
                    int nd = curD + w;
                    if (nd < depth[nb])
                    {
                        depth[nb] = nd;
                        if (w == 0)
                        {
                            head = (head - 1 + dqCap) % dqCap;
                            dq[head] = nb;
                        }
                        else
                        {
                            dq[tail] = nb;
                            tail = (tail + 1) % dqCap;
                        }
                    }
                }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool IsSuperTriangle(in Tri t)
        {
            return t.V0 < k_SuperOffset || t.V1 < k_SuperOffset || t.V2 < k_SuperOffset;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool IsInteriorTriangle(int tIdx)
        {
            Tri* tris = (Tri*)m_Tris.UnsafePtr;
            int* depth = (int*)m_TriDepth.UnsafePtr;
            if (tIdx < 0 || tIdx >= m_TriCount || tris[tIdx].Alive == 0)
                return false;
            if (IsSuperTriangle(tris[tIdx]))
                return false;
            int d = depth[tIdx];
            return d != int.MaxValue && (d & 1) == 1;
        }

        internal void ExtractOutput(
            ref NativeArray<float2> outVertices,
            out int outVertexCount,
            ref NativeArray<int> outIndices,
            out int outIndexCount,
            ref NativeArray<int2> outEdges,
            out int outEdgeCount,
            bool requireConstrained)
        {
            Tri* tris = (Tri*)m_Tris.UnsafePtr;
            int* depth = (int*)m_TriDepth.UnsafePtr;

            int realVertCount = m_VertexCount - k_SuperOffset;
            int vc = math.min(realVertCount, outVertices.Length);
            for (int i = 0; i < vc; i++)
            {
                double2 p = m_Verts[k_SuperOffset + i];
                outVertices[i] = new float2((float)p.x, (float)p.y);
            }
            outVertexCount = vc;

            int ic = 0;
            int ec = 0;
            int maxIndices = outIndices.Length;
            int maxEdges = outEdges.Length;
            double minArea = m_Scale * m_Scale * 1e-13;

            for (int t = 0; t < m_TriCount; t++)
            {
                if (tris[t].Alive == 0) continue;
                Tri ct = tris[t];
                if (IsSuperTriangle(ct)) continue;
                if (requireConstrained)
                {
                    int d = depth[t];
                    if (d == int.MaxValue || (d & 1) == 0)
                        continue;
                }

                int v0 = ct.V0 - k_SuperOffset;
                int v1 = ct.V1 - k_SuperOffset;
                int v2 = ct.V2 - k_SuperOffset;
                if (v0 < 0 || v0 >= vc || v1 < 0 || v1 >= vc || v2 < 0 || v2 >= vc)
                    continue;

                double area2 = Cross2D(m_Verts[ct.V0], m_Verts[ct.V1], m_Verts[ct.V2]);
                if (math.abs(area2) <= minArea)
                    continue;

                if (ic + 3 <= maxIndices)
                {
                    outIndices[ic++] = v0;
                    outIndices[ic++] = v1;
                    outIndices[ic++] = v2;
                }

                for (int k = 0; k < 3; k++)
                {
                    if (!ct.IsConstrained(k)) continue;
                    int nb = ct.GetN(k);
                    bool nbInside = nb >= 0 && tris[nb].Alive != 0 && !IsSuperTriangle(tris[nb]) &&
                                    (!requireConstrained || (depth[nb] != int.MaxValue && (depth[nb] & 1) == 1));
                    if (nbInside && nb < t)
                        continue;
                    int ea = ct.GetV((k + 1) % 3) - k_SuperOffset;
                    int eb = ct.GetV((k + 2) % 3) - k_SuperOffset;
                    if (ea >= 0 && ea < vc && eb >= 0 && eb < vc && ec < maxEdges)
                        outEdges[ec++] = new int2(ea, eb);
                }
            }

            outIndexCount = ic;
            outEdgeCount = ec;
        }

        internal int LocateTriangle(double2 p, out int onEdge)
        {
            onEdge = -1;
            Tri* tris = (Tri*)m_Tris.UnsafePtr;
            int cur = m_LastTri;
            if (cur < 0 || cur >= m_TriCount || tris[cur].Alive == 0)
                cur = 0;

            double edgeEps = m_Scale * m_Scale * 1e-12;
            int maxWalk = m_TriCount + 16;

            for (int step = 0; step < maxWalk; step++)
            {
                Tri ct = tris[cur];
                double2 v0 = m_Verts[ct.V0];
                double2 v1 = m_Verts[ct.V1];
                double2 v2 = m_Verts[ct.V2];

                double e0 = Cross2D(v1, v2, p);
                double e1 = Cross2D(v2, v0, p);
                double e2 = Cross2D(v0, v1, p);

                if (e0 >= -edgeEps && e1 >= -edgeEps && e2 >= -edgeEps)
                {
                    if (e0 <= edgeEps) onEdge = 0;
                    else if (e1 <= edgeEps) onEdge = 1;
                    else if (e2 <= edgeEps) onEdge = 2;
                    else onEdge = -1;
                    m_LastTri = cur;
                    return cur;
                }

                int bestEdge = 0;
                double minVal = e0;
                if (e1 < minVal) { minVal = e1; bestEdge = 1; }
                if (e2 < minVal) { bestEdge = 2; }

                int next = ct.GetN(bestEdge);
                if (next < 0)
                {
                    if (e0 < -edgeEps && ct.N0 >= 0) next = ct.N0;
                    else if (e1 < -edgeEps && ct.N1 >= 0) next = ct.N1;
                    else if (e2 < -edgeEps && ct.N2 >= 0) next = ct.N2;
                    else break;
                }
                cur = next;
            }

            for (int t = 0; t < m_TriCount; t++)
            {
                if (tris[t].Alive == 0) continue;
                Tri ct = tris[t];
                double e0 = Cross2D(m_Verts[ct.V1], m_Verts[ct.V2], p);
                double e1 = Cross2D(m_Verts[ct.V2], m_Verts[ct.V0], p);
                double e2 = Cross2D(m_Verts[ct.V0], m_Verts[ct.V1], p);
                if (e0 >= -edgeEps && e1 >= -edgeEps && e2 >= -edgeEps)
                {
                    if (e0 <= edgeEps) onEdge = 0;
                    else if (e1 <= edgeEps) onEdge = 1;
                    else if (e2 <= edgeEps) onEdge = 2;
                    else onEdge = -1;
                    m_LastTri = t;
                    return t;
                }
            }
            return -1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void PushFlip(ref int stackTop, int triIdx, int edgeIdx)
        {
            if (stackTop < m_FlipStack.MaxSize)
            {
                m_FlipStack[stackTop++] = new FlipItem { TriIdx = triIdx, EdgeIdx = edgeIdx };
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int FindNeighborSlot(in Tri t, int neighborTri)
        {
            if (t.N0 == neighborTri) return 0;
            if (t.N1 == neighborTri) return 1;
            if (t.N2 == neighborTri) return 2;
            return -1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void ReplaceNeighbor(Tri* tris, int targetTri, int oldNb, int newNb)
        {
            if (targetTri < 0) return;
            if (tris[targetTri].N0 == oldNb) tris[targetTri].N0 = newNb;
            else if (tris[targetTri].N1 == oldNb) tris[targetTri].N1 = newNb;
            else if (tris[targetTri].N2 == oldNb) tris[targetTri].N2 = newNb;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static double DistSq(double2 a, double2 b)
        {
            double dx = a.x - b.x;
            double dy = a.y - b.y;
            return dx * dx + dy * dy;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsBetween(double2 a, double2 b, double2 p)
        {
            double dot = (p.x - a.x) * (b.x - a.x) + (p.y - a.y) * (b.y - a.y);
            if (dot <= 0.0) return false;
            double lenSq = DistSq(a, b);
            return dot < lenSq;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool SegmentsStrictlyIntersect(double2 a, double2 b, double2 c, double2 d, double tol)
        {
            double o1 = Cross2D(a, b, c);
            double o2 = Cross2D(a, b, d);
            if (!((o1 < -tol && o2 > tol) || (o1 > tol && o2 < -tol)))
                return false;
            double o3 = Cross2D(c, d, a);
            double o4 = Cross2D(c, d, b);
            return (o3 < -tol && o4 > tol) || (o3 > tol && o4 < -tol);
        }

        private static void SortOrderKeys(OrderKey* arr, int lo, int hi)
        {
            if (lo >= hi) return;
            if (hi - lo <= 16)
            {
                for (int i = lo + 1; i <= hi; i++)
                {
                    OrderKey key = arr[i];
                    int j = i - 1;
                    while (j >= lo && arr[j].Key > key.Key)
                    {
                        arr[j + 1] = arr[j];
                        j--;
                    }
                    arr[j + 1] = key;
                }
                return;
            }
            double pivot = arr[lo + ((hi - lo) >> 1)].Key;
            int l = lo, r = hi;
            while (l <= r)
            {
                while (arr[l].Key < pivot) l++;
                while (arr[r].Key > pivot) r--;
                if (l <= r)
                {
                    OrderKey tmp = arr[l];
                    arr[l] = arr[r];
                    arr[r] = tmp;
                    l++;
                    r--;
                }
            }
            if (lo < r) SortOrderKeys(arr, lo, r);
            if (l < hi) SortOrderKeys(arr, l, hi);
        }

        public void Dispose()
        {
            m_Verts.Dispose();
            m_VTri.Dispose();
            m_Tris.Dispose();
            m_FlipStack.Dispose();
            m_TriDepth.Dispose();
            m_BfsDeque.Dispose();
        }
    }
}
