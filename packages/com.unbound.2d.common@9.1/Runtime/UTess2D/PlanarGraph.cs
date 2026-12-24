using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Mathematics;

namespace UnityEngine.U2D.Common.UTess
{
    internal unsafe struct PlanarGraph
    {
        private const int k_MaxVerts = 65536;
        private const int k_MaxSplits = 262144;
        private const int k_MaxSplitEdges = 262144;

        private struct VertSortItem
        {
            public double X;
            public double Y;
            public int OrigIndex;
        }

        private struct SegItem
        {
            public int A;
            public int B;
            public double MinX;
            public double MaxX;
            public double MinY;
            public double MaxY;
        }

        private struct SplitEvent
        {
            public int EdgeIdx;
            public double T;
            public int VertIdx;
        }

        internal static bool Validate(
            Allocator allocator,
            in NativeArray<float2> inputPoints,
            int pointCount,
            in NativeArray<int2> inputEdges,
            int edgeCount,
            ref Array<float2> outputPoints,
            out int outputPointCount,
            ref Array<int2> outputEdges,
            out int outputEdgeCount)
        {
            outputPointCount = 0;
            outputEdgeCount = 0;

            if (pointCount < 3 || pointCount >= 65536)
                return false;

            // Validate finiteness and compute bounding scale.
            double minX = double.MaxValue, minY = double.MaxValue;
            double maxX = double.MinValue, maxY = double.MinValue;
            for (int i = 0; i < pointCount; i++)
            {
                float2 p = inputPoints[i];
                if (!math.all(math.isfinite(p)))
                    return false;
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.y < minY) minY = p.y;
                if (p.y > maxY) maxY = p.y;
            }

            if (edgeCount <= 0)
            {
                if (pointCount > outputPoints.MaxSize)
                    return false;
                for (int i = 0; i < pointCount; i++)
                    outputPoints[i] = inputPoints[i];
                outputPointCount = pointCount;
                outputEdgeCount = 0;
                return true;
            }

            double span = math.max(maxX - minX, maxY - minY);
            double eps = math.max(1e-6, span * 1e-6);
            double epsSq = eps * eps;

            var sortItems = new NativeArray<VertSortItem>(pointCount, allocator, NativeArrayOptions.UninitializedMemory);
            var remap = new NativeArray<int>(pointCount, allocator, NativeArrayOptions.UninitializedMemory);
            int initVerts = math.min(math.max(pointCount * 2, 64), k_MaxVerts);
            var verts = new Array<double2>(initVerts, k_MaxVerts, allocator, NativeArrayOptions.UninitializedMemory);
            var rawEdges = new NativeArray<int2>(edgeCount, allocator, NativeArrayOptions.UninitializedMemory);
            var segs = new NativeArray<SegItem>(edgeCount, allocator, NativeArrayOptions.UninitializedMemory);
            var splits = new Array<SplitEvent>(math.min(math.max(edgeCount * 2, 64), k_MaxSplits), k_MaxSplits, allocator, NativeArrayOptions.UninitializedMemory);
            var splitEdges = new Array<int2>(math.min(math.max(edgeCount * 2, 64), k_MaxSplitEdges), k_MaxSplitEdges, allocator, NativeArrayOptions.UninitializedMemory);

            try
            {
                VertSortItem* sortPtr = (VertSortItem*)NativeArrayUnsafeUtility.GetUnsafePtr(sortItems);
                int* remapPtr = (int*)NativeArrayUnsafeUtility.GetUnsafePtr(remap);
                for (int i = 0; i < pointCount; i++)
                {
                    float2 p = inputPoints[i];
                    sortPtr[i] = new VertSortItem { X = p.x, Y = p.y, OrigIndex = i };
                }

                SortVertItems(sortPtr, 0, pointCount - 1);

                // Merge coincident vertices using sorted X window.
                // Because sortPtr is sorted by (X, Y), verts[0..initialUnique-1] is sorted by X.
                int uniqueCount = 0;
                for (int i = 0; i < pointCount; i++)
                {
                    double x = sortPtr[i].X;
                    double y = sortPtr[i].Y;
                    int found = -1;

                    for (int j = i - 1; j >= 0; j--)
                    {
                        double dx = x - sortPtr[j].X;
                        if (dx > eps)
                            break;
                        double dy = y - sortPtr[j].Y;
                        if (dx * dx + dy * dy <= epsSq)
                        {
                            found = remapPtr[sortPtr[j].OrigIndex];
                            break;
                        }
                    }

                    if (found < 0)
                    {
                        if (uniqueCount >= verts.MaxSize)
                            return false;
                        found = uniqueCount++;
                        verts[found] = new double2(x, y);
                    }
                    remapPtr[sortPtr[i].OrigIndex] = found;
                }

                if (uniqueCount < 3)
                    return false;

                int initialUnique = uniqueCount;

                // Remap edges, drop self-loops and invalid indices, canonicalize (min, max), deduplicate.
                int2* rawEdgePtr = (int2*)NativeArrayUnsafeUtility.GetUnsafePtr(rawEdges);
                int validEdgeCount = 0;
                for (int i = 0; i < edgeCount; i++)
                {
                    int2 e = inputEdges[i];
                    if (e.x < 0 || e.x >= pointCount || e.y < 0 || e.y >= pointCount)
                        continue;
                    int a = remapPtr[e.x];
                    int b = remapPtr[e.y];
                    if (a == b)
                        continue;
                    if (a > b)
                    {
                        int tmp = a;
                        a = b;
                        b = tmp;
                    }
                    rawEdgePtr[validEdgeCount++] = new int2(a, b);
                }

                if (validEdgeCount == 0)
                {
                    if (uniqueCount > outputPoints.MaxSize)
                        return false;
                    for (int i = 0; i < uniqueCount; i++)
                    {
                        double2 v = verts[i];
                        outputPoints[i] = new float2((float)v.x, (float)v.y);
                    }
                    outputPointCount = uniqueCount;
                    outputEdgeCount = 0;
                    return true;
                }

                SortEdges(rawEdgePtr, 0, validEdgeCount - 1);
                int dedupEdgeCount = 0;
                for (int i = 0; i < validEdgeCount; i++)
                {
                    if (dedupEdgeCount == 0 ||
                        rawEdgePtr[i].x != rawEdgePtr[dedupEdgeCount - 1].x ||
                        rawEdgePtr[i].y != rawEdgePtr[dedupEdgeCount - 1].y)
                    {
                        rawEdgePtr[dedupEdgeCount++] = rawEdgePtr[i];
                    }
                }

                // Build X-sorted segment array for sweep-line intersection detection.
                SegItem* segPtr = (SegItem*)NativeArrayUnsafeUtility.GetUnsafePtr(segs);
                for (int i = 0; i < dedupEdgeCount; i++)
                {
                    int a = rawEdgePtr[i].x;
                    int b = rawEdgePtr[i].y;
                    double2 pa = verts[a];
                    double2 pb = verts[b];
                    segPtr[i] = new SegItem
                    {
                        A = a,
                        B = b,
                        MinX = math.min(pa.x, pb.x),
                        MaxX = math.max(pa.x, pb.x),
                        MinY = math.min(pa.y, pb.y),
                        MaxY = math.max(pa.y, pb.y),
                    };
                }
                SortSegsByMinX(segPtr, 0, dedupEdgeCount - 1);

                int splitCount = 0;
                // Sweep-line segment-segment intersections (proper crossings, T-junctions, collinear overlaps).
                for (int i = 0; i < dedupEdgeCount; i++)
                {
                    SegItem si = segPtr[i];
                    double2 a0 = verts[si.A];
                    double2 a1 = verts[si.B];
                    double dax = a1.x - a0.x;
                    double day = a1.y - a0.y;
                    double daLenSq = dax * dax + day * day;
                    if (daLenSq <= epsSq)
                        continue;

                    for (int j = i + 1; j < dedupEdgeCount; j++)
                    {
                        SegItem sj = segPtr[j];
                        if (sj.MinX > si.MaxX + eps)
                            break;
                        if (sj.MaxY < si.MinY - eps || sj.MinY > si.MaxY + eps)
                            continue;

                        bool shareEndpoint = (si.A == sj.A || si.A == sj.B || si.B == sj.A || si.B == sj.B);
                        double2 b0 = verts[sj.A];
                        double2 b1 = verts[sj.B];
                        double dbx = b1.x - b0.x;
                        double dby = b1.y - b0.y;
                        double dbLenSq = dbx * dbx + dby * dby;
                        if (dbLenSq <= epsSq)
                            continue;

                        double denom = dax * dby - day * dbx;
                        double scaleCross = math.sqrt(daLenSq * dbLenSq);

                        if (math.abs(denom) <= 1e-10 * scaleCross)
                        {
                            double distLine = math.abs((b0.x - a0.x) * day - (b0.y - a0.y) * dax) / math.sqrt(daLenSq);
                            if (distLine <= eps)
                            {
                                if (!TryAddCollinearPoint(b0, sj.A, i, a0, dax, day, daLenSq, eps, ref splits, ref splitCount)) return false;
                                if (!TryAddCollinearPoint(b1, sj.B, i, a0, dax, day, daLenSq, eps, ref splits, ref splitCount)) return false;
                                if (!TryAddCollinearPoint(a0, si.A, j, b0, dbx, dby, dbLenSq, eps, ref splits, ref splitCount)) return false;
                                if (!TryAddCollinearPoint(a1, si.B, j, b0, dbx, dby, dbLenSq, eps, ref splits, ref splitCount)) return false;
                            }
                            continue;
                        }

                        if (shareEndpoint)
                            continue;

                        double qpx = b0.x - a0.x;
                        double qpy = b0.y - a0.y;
                        double t = (qpx * dby - qpy * dbx) / denom;
                        double u = (qpx * day - qpy * dax) / denom;

                        double tEps = eps / math.sqrt(daLenSq);
                        double uEps = eps / math.sqrt(dbLenSq);

                        if (t < -tEps || t > 1.0 + tEps || u < -uEps || u > 1.0 + uEps)
                            continue;

                        double tc = math.clamp(t, 0.0, 1.0);
                        double uc = math.clamp(u, 0.0, 1.0);
                        double2 ip = new double2(a0.x + tc * dax, a0.y + tc * day);

                        int vIdx;
                        if (tc <= tEps)
                            vIdx = si.A;
                        else if (tc >= 1.0 - tEps)
                            vIdx = si.B;
                        else if (uc <= uEps)
                            vIdx = sj.A;
                        else if (uc >= 1.0 - uEps)
                            vIdx = sj.B;
                        else
                        {
                            vIdx = FindOrAddVertex(ref verts, initialUnique, ref uniqueCount, ip, eps, epsSq);
                            if (vIdx < 0)
                                return false;
                        }

                        if (vIdx != si.A && vIdx != si.B)
                        {
                            if (splitCount >= splits.MaxSize) return false;
                            splits[splitCount++] = new SplitEvent { EdgeIdx = i, T = tc, VertIdx = vIdx };
                        }
                        if (vIdx != sj.A && vIdx != sj.B)
                        {
                            if (splitCount >= splits.MaxSize) return false;
                            splits[splitCount++] = new SplitEvent { EdgeIdx = j, T = uc, VertIdx = vIdx };
                        }
                    }
                }

                // Split edges if any existing vertex lies strictly on their interior (T-junctions),
                // using binary search on the X-sorted prefix verts[0..initialUnique-1].
                double2* vertPtr = (double2*)verts.UnsafePtr;
                for (int i = 0; i < dedupEdgeCount; i++)
                {
                    SegItem si = segPtr[i];
                    double2 a0 = vertPtr[si.A];
                    double2 a1 = vertPtr[si.B];
                    double dax = a1.x - a0.x;
                    double day = a1.y - a0.y;
                    double daLenSq = dax * dax + day * day;
                    if (daLenSq <= epsSq)
                        continue;
                    double invLen = 1.0 / math.sqrt(daLenSq);
                    double tEps = eps * invLen;

                    int startV = LowerBoundX(vertPtr, initialUnique, si.MinX - eps);
                    for (int v = startV; v < initialUnique; v++)
                    {
                        double2 pv = vertPtr[v];
                        if (pv.x > si.MaxX + eps)
                            break;
                        if (v == si.A || v == si.B)
                            continue;
                        if (pv.y < si.MinY - eps || pv.y > si.MaxY + eps)
                            continue;
                        double cross = math.abs((pv.x - a0.x) * day - (pv.y - a0.y) * dax) * invLen;
                        if (cross > eps)
                            continue;
                        double t = ((pv.x - a0.x) * dax + (pv.y - a0.y) * day) / daLenSq;
                        if (t > tEps && t < 1.0 - tEps)
                        {
                            if (splitCount >= splits.MaxSize) return false;
                            splits[splitCount++] = new SplitEvent { EdgeIdx = i, T = t, VertIdx = v };
                        }
                    }
                }

                // Emit final split edges.
                int finalEdgeRawCount = 0;
                if (splitCount == 0)
                {
                    if (dedupEdgeCount > splitEdges.MaxSize) return false;
                    for (int i = 0; i < dedupEdgeCount; i++)
                        splitEdges[finalEdgeRawCount++] = new int2(segPtr[i].A, segPtr[i].B);
                }
                else
                {
                    SplitEvent* splitPtr = (SplitEvent*)splits.UnsafePtr;
                    SortSplits(splitPtr, 0, splitCount - 1);

                    int spCursor = 0;
                    for (int i = 0; i < dedupEdgeCount; i++)
                    {
                        int curV = segPtr[i].A;
                        int endV = segPtr[i].B;
                        while (spCursor < splitCount && splitPtr[spCursor].EdgeIdx == i)
                        {
                            int nextV = splitPtr[spCursor++].VertIdx;
                            if (nextV != curV && nextV != endV)
                            {
                                if (!AddCanonicalEdge(ref splitEdges, ref finalEdgeRawCount, curV, nextV)) return false;
                                curV = nextV;
                            }
                        }
                        if (curV != endV)
                        {
                            if (!AddCanonicalEdge(ref splitEdges, ref finalEdgeRawCount, curV, endV)) return false;
                        }
                    }
                }

                // Sort and deduplicate final edges.
                int2* finalPtr = (int2*)splitEdges.UnsafePtr;
                if (finalEdgeRawCount > 1)
                    SortEdges(finalPtr, 0, finalEdgeRawCount - 1);

                if (uniqueCount > outputPoints.MaxSize)
                    return false;

                int outEC = 0;
                for (int i = 0; i < finalEdgeRawCount; i++)
                {
                    int2 e = finalPtr[i];
                    if (e.x == e.y)
                        continue;
                    if (outEC > 0 && outputEdges[outEC - 1].x == e.x && outputEdges[outEC - 1].y == e.y)
                        continue;
                    if (outEC >= outputEdges.MaxSize)
                        return false;
                    outputEdges[outEC++] = e;
                }

                for (int i = 0; i < uniqueCount; i++)
                {
                    double2 v = verts[i];
                    outputPoints[i] = new float2((float)v.x, (float)v.y);
                }

                outputPointCount = uniqueCount;
                outputEdgeCount = outEC;
                return uniqueCount >= 3;
            }
            finally
            {
                sortItems.Dispose();
                remap.Dispose();
                verts.Dispose();
                rawEdges.Dispose();
                segs.Dispose();
                splits.Dispose();
                splitEdges.Dispose();
            }
        }

        private static int LowerBoundX(double2* verts, int count, double targetX)
        {
            int lo = 0, hi = count;
            while (lo < hi)
            {
                int mid = lo + ((hi - lo) >> 1);
                if (verts[mid].x < targetX) lo = mid + 1;
                else hi = mid;
            }
            return lo;
        }

        private static bool TryAddCollinearPoint(
            double2 p,
            int vIdx,
            int edgeIdx,
            double2 a0,
            double dax,
            double day,
            double daLenSq,
            double eps,
            ref Array<SplitEvent> splits,
            ref int splitCount)
        {
            double t = ((p.x - a0.x) * dax + (p.y - a0.y) * day) / daLenSq;
            double tEps = eps / math.sqrt(daLenSq);
            if (t > tEps && t < 1.0 - tEps)
            {
                if (splitCount >= splits.MaxSize)
                    return false;
                splits[splitCount++] = new SplitEvent { EdgeIdx = edgeIdx, T = t, VertIdx = vIdx };
            }
            return true;
        }

        private static int FindOrAddVertex(
            ref Array<double2> verts,
            int sortedPrefixCount,
            ref int uniqueCount,
            double2 p,
            double eps,
            double epsSq)
        {
            double2* vp = (double2*)verts.UnsafePtr;
            int start = LowerBoundX(vp, sortedPrefixCount, p.x - eps);
            for (int i = start; i < sortedPrefixCount; i++)
            {
                double dx = vp[i].x - p.x;
                if (dx > eps) break;
                double dy = vp[i].y - p.y;
                if (dx * dx + dy * dy <= epsSq)
                    return i;
            }
            for (int i = sortedPrefixCount; i < uniqueCount; i++)
            {
                double dx = vp[i].x - p.x;
                double dy = vp[i].y - p.y;
                if (dx * dx + dy * dy <= epsSq)
                    return i;
            }
            if (uniqueCount >= verts.MaxSize)
                return -1;
            int idx = uniqueCount++;
            verts[idx] = p;
            return idx;
        }

        private static bool AddCanonicalEdge(ref Array<int2> edges, ref int count, int a, int b)
        {
            if (a == b) return true;
            if (count >= edges.MaxSize) return false;
            if (a > b) { int t = a; a = b; b = t; }
            edges[count++] = new int2(a, b);
            return true;
        }

        private static void SortVertItems(VertSortItem* arr, int lo, int hi)
        {
            if (lo >= hi) return;
            if (hi - lo <= 16)
            {
                for (int i = lo + 1; i <= hi; i++)
                {
                    VertSortItem key = arr[i];
                    int j = i - 1;
                    while (j >= lo && (arr[j].X > key.X || (arr[j].X == key.X && arr[j].Y > key.Y)))
                    {
                        arr[j + 1] = arr[j];
                        j--;
                    }
                    arr[j + 1] = key;
                }
                return;
            }

            int mid = lo + ((hi - lo) >> 1);
            VertSortItem pivot = arr[mid];
            int l = lo, r = hi;
            while (l <= r)
            {
                while (arr[l].X < pivot.X || (arr[l].X == pivot.X && arr[l].Y < pivot.Y)) l++;
                while (arr[r].X > pivot.X || (arr[r].X == pivot.X && arr[r].Y > pivot.Y)) r--;
                if (l <= r)
                {
                    VertSortItem tmp = arr[l];
                    arr[l] = arr[r];
                    arr[r] = tmp;
                    l++;
                    r--;
                }
            }
            if (lo < r) SortVertItems(arr, lo, r);
            if (l < hi) SortVertItems(arr, l, hi);
        }

        private static void SortSegsByMinX(SegItem* arr, int lo, int hi)
        {
            if (lo >= hi) return;
            if (hi - lo <= 16)
            {
                for (int i = lo + 1; i <= hi; i++)
                {
                    SegItem key = arr[i];
                    int j = i - 1;
                    while (j >= lo && arr[j].MinX > key.MinX)
                    {
                        arr[j + 1] = arr[j];
                        j--;
                    }
                    arr[j + 1] = key;
                }
                return;
            }
            double pivot = arr[lo + ((hi - lo) >> 1)].MinX;
            int l = lo, r = hi;
            while (l <= r)
            {
                while (arr[l].MinX < pivot) l++;
                while (arr[r].MinX > pivot) r--;
                if (l <= r)
                {
                    SegItem tmp = arr[l];
                    arr[l] = arr[r];
                    arr[r] = tmp;
                    l++;
                    r--;
                }
            }
            if (lo < r) SortSegsByMinX(arr, lo, r);
            if (l < hi) SortSegsByMinX(arr, l, hi);
        }

        private static void SortEdges(int2* arr, int lo, int hi)
        {
            if (lo >= hi) return;
            if (hi - lo <= 16)
            {
                for (int i = lo + 1; i <= hi; i++)
                {
                    int2 key = arr[i];
                    int j = i - 1;
                    while (j >= lo && (arr[j].x > key.x || (arr[j].x == key.x && arr[j].y > key.y)))
                    {
                        arr[j + 1] = arr[j];
                        j--;
                    }
                    arr[j + 1] = key;
                }
                return;
            }
            int2 pivot = arr[lo + ((hi - lo) >> 1)];
            int l = lo, r = hi;
            while (l <= r)
            {
                while (arr[l].x < pivot.x || (arr[l].x == pivot.x && arr[l].y < pivot.y)) l++;
                while (arr[r].x > pivot.x || (arr[r].x == pivot.x && arr[r].y > pivot.y)) r--;
                if (l <= r)
                {
                    int2 tmp = arr[l];
                    arr[l] = arr[r];
                    arr[r] = tmp;
                    l++;
                    r--;
                }
            }
            if (lo < r) SortEdges(arr, lo, r);
            if (l < hi) SortEdges(arr, l, hi);
        }

        private static void SortSplits(SplitEvent* arr, int lo, int hi)
        {
            if (lo >= hi) return;
            if (hi - lo <= 16)
            {
                for (int i = lo + 1; i <= hi; i++)
                {
                    SplitEvent key = arr[i];
                    int j = i - 1;
                    while (j >= lo && (arr[j].EdgeIdx > key.EdgeIdx || (arr[j].EdgeIdx == key.EdgeIdx && arr[j].T > key.T)))
                    {
                        arr[j + 1] = arr[j];
                        j--;
                    }
                    arr[j + 1] = key;
                }
                return;
            }
            SplitEvent pivot = arr[lo + ((hi - lo) >> 1)];
            int l = lo, r = hi;
            while (l <= r)
            {
                while (arr[l].EdgeIdx < pivot.EdgeIdx || (arr[l].EdgeIdx == pivot.EdgeIdx && arr[l].T < pivot.T)) l++;
                while (arr[r].EdgeIdx > pivot.EdgeIdx || (arr[r].EdgeIdx == pivot.EdgeIdx && arr[r].T > pivot.T)) r--;
                if (l <= r)
                {
                    SplitEvent tmp = arr[l];
                    arr[l] = arr[r];
                    arr[r] = tmp;
                    l++;
                    r--;
                }
            }
            if (lo < r) SortSplits(arr, lo, r);
            if (l < hi) SortSplits(arr, l, hi);
        }
    }
}
