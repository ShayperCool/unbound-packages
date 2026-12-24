// Clean-room Unbound VectorGraphics Sweep-Line Polygon Triangulator & Boolean Clipper (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.VectorGraphics
{
    /// <summary>
    /// Clean-room planar vertical-slab triangulator with disjoint contour island partitioning
    /// and automatic UInt16 mesh chunk-splitting. Supports arbitrary multi-contour polygons,
    /// holes, self-intersections, OddEven / NonZero winding rules, and simultaneous polygon clipping.
    /// </summary>
    internal static class VectorClip
    {
        private const int MaxChunkVertices = 60000;

        internal struct MeshChunk
        {
            public Vector2[] Vertices;
            public ushort[] Indices;
        }

        internal struct ClipLayer
        {
            public List<List<Vector2>> Contours;
            public FillMode FillMode;
        }

        private struct RawEdge
        {
            public double X0, Y0, X1, Y1;
            public int GroupId; // 0 = subject, 1..N = clipper layers
            public int Dir;     // +1 if original went left->right, -1 if right->left
        }

        private struct SplitParam
        {
            public int EdgeIndex;
            public double T;
        }

        private struct ActiveEdge
        {
            public double X0, Y0, X1, Y1;
            public double InvDx;
            public int GroupId;
            public int Dir;
            public double MidY;
            public double Slope;
        }

        private readonly struct VertexKey : IEquatable<VertexKey>
        {
            public readonly long Qx;
            public readonly long Qy;

            public VertexKey(float x, float y)
            {
                Qx = (long)Math.Round(x * 4096.0);
                Qy = (long)Math.Round(y * 4096.0);
            }

            public bool Equals(VertexKey other) => Qx == other.Qx && Qy == other.Qy;
            public override bool Equals(object obj) => obj is VertexKey k && Equals(k);
            public override int GetHashCode() => unchecked((int)(Qx * 73856093L ^ Qy * 19349663L));
        }

        private struct ContourBox
        {
            public int Index;
            public float MinX, MinY, MaxX, MaxY;
        }

        private sealed class Scratch
        {
            public readonly List<RawEdge> RawEdges = new List<RawEdge>(128);
            public readonly List<SplitParam> Splits = new List<SplitParam>(64);
            public readonly List<RawEdge> SubEdges = new List<RawEdge>(256);
            public readonly List<double> XCoords = new List<double>(256);
            public readonly List<ActiveEdge> Active = new List<ActiveEdge>(32);
            public readonly List<Vector2> OutVerts = new List<Vector2>(256);
            public readonly List<ushort> OutIndices = new List<ushort>(512);
            public readonly Dictionary<VertexKey, ushort> VertMap = new Dictionary<VertexKey, ushort>(256);
            public readonly List<int> SortedEdgeIndices = new List<int>(128);
            public readonly List<int> IntervalActive = new List<int>(32);
            public readonly List<double> SplitTs = new List<double>(8);
            public int[] GroupWindings = new int[8];
            public FillMode[] GroupModes = new FillMode[8];
        }

        [ThreadStatic]
        private static Scratch s_Scratch;

        private static Scratch GetScratch()
        {
            if (s_Scratch == null)
                s_Scratch = new Scratch();
            return s_Scratch;
        }

        /// <summary>
        /// Triangulates subject contours honoring fillMode, optionally intersected with zero or more clip layers.
        /// Partitions disjoint contour islands to avoid cross-contour O(N^2) slicing and splits chunks cleanly at 65535 vertices.
        /// </summary>
        public static void TriangulateAndClipChunked(
            List<List<Vector2>> subjectContours,
            FillMode subjectFillMode,
            List<ClipLayer> clipLayers,
            bool isConvexHint,
            List<MeshChunk> outChunks)
        {
            if (subjectContours == null || subjectContours.Count == 0)
                return;

            bool hasClip = clipLayers != null && clipLayers.Count > 0;

            // O(N) convex fan fast-path for simple unclipped convex shapes (rects, circles, ellipses)
            if (!hasClip && isConvexHint && subjectContours.Count == 1)
            {
                var ring = subjectContours[0];
                int n = ring.Count;
                if (n >= 3)
                {
                    if ((ring[0] - ring[n - 1]).sqrMagnitude <= VectorUtils.Epsilon)
                        n--;
                    if (n >= 3 && n <= MaxChunkVertices)
                    {
                        var v = new Vector2[n];
                        for (int i = 0; i < n; i++)
                            v[i] = ring[i];
                        var idx = new ushort[(n - 2) * 3];
                        int k = 0;
                        for (int i = 1; i < n - 1; i++)
                        {
                            idx[k++] = 0;
                            idx[k++] = (ushort)i;
                            idx[k++] = (ushort)(i + 1);
                        }
                        outChunks.Add(new MeshChunk { Vertices = v, Indices = idx });
                        return;
                    }
                }
            }

            var sc = GetScratch();
            sc.OutVerts.Clear();
            sc.OutIndices.Clear();
            sc.VertMap.Clear();

            if (subjectContours.Count <= 1)
            {
                TriangulateIsland(sc, subjectContours, subjectFillMode, clipLayers, outChunks);
            }
            else
            {
                // Partition subject contours into disjoint AABB islands so independent subpaths
                // (e.g., many separate glyphs or dots in a compound path) never slice each other.
                var islands = PartitionDisjointIslands(subjectContours);
                for (int i = 0; i < islands.Count; i++)
                {
                    TriangulateIsland(sc, islands[i], subjectFillMode, clipLayers, outChunks);
                }
            }

            FlushCurrentChunk(sc, outChunks);
        }

        private static List<List<List<Vector2>>> PartitionDisjointIslands(List<List<Vector2>> contours)
        {
            int cCount = contours.Count;
            var boxes = new ContourBox[cCount];
            var parent = new int[cCount];

            for (int i = 0; i < cCount; i++)
            {
                parent[i] = i;
                var ring = contours[i];
                float minX = float.PositiveInfinity, minY = float.PositiveInfinity;
                float maxX = float.NegativeInfinity, maxY = float.NegativeInfinity;
                if (ring != null)
                {
                    for (int p = 0; p < ring.Count; p++)
                    {
                        Vector2 pt = ring[p];
                        if (pt.x < minX) minX = pt.x;
                        if (pt.y < minY) minY = pt.y;
                        if (pt.x > maxX) maxX = pt.x;
                        if (pt.y > maxY) maxY = pt.y;
                    }
                }
                boxes[i] = new ContourBox { Index = i, MinX = minX, MinY = minY, MaxX = maxX, MaxY = maxY };
            }

            // Sweep-line by MinX to union overlapping contour AABBs in O(C log C + K)
            Array.Sort(boxes, (a, b) => a.MinX.CompareTo(b.MinX));
            var active = new List<ContourBox>(16);
            const float pad = 1e-4f;

            for (int i = 0; i < cCount; i++)
            {
                ContourBox cur = boxes[i];
                if (float.IsPositiveInfinity(cur.MinX))
                    continue;

                for (int a = active.Count - 1; a >= 0; a--)
                {
                    ContourBox other = active[a];
                    if (other.MaxX + pad < cur.MinX)
                    {
                        active.RemoveAt(a);
                        continue;
                    }
                    if (!(other.MaxY + pad < cur.MinY || other.MinY - pad > cur.MaxY))
                    {
                        Union(parent, cur.Index, other.Index);
                    }
                }
                active.Add(cur);
            }

            var groups = new Dictionary<int, List<List<Vector2>>>();
            for (int i = 0; i < cCount; i++)
            {
                if (contours[i] == null || contours[i].Count < 3)
                    continue;
                int root = Find(parent, i);
                if (!groups.TryGetValue(root, out var list))
                {
                    list = new List<List<Vector2>>(2);
                    groups[root] = list;
                }
                list.Add(contours[i]);
            }

            var result = new List<List<List<Vector2>>>(groups.Count);
            foreach (var kv in groups)
                result.Add(kv.Value);
            return result;
        }

        private static int Find(int[] parent, int x)
        {
            while (parent[x] != x)
            {
                parent[x] = parent[parent[x]];
                x = parent[x];
            }
            return x;
        }

        private static void Union(int[] parent, int a, int b)
        {
            int ra = Find(parent, a);
            int rb = Find(parent, b);
            if (ra != rb)
                parent[rb] = ra;
        }

        private static void TriangulateIsland(
            Scratch sc,
            List<List<Vector2>> subjectContours,
            FillMode subjectFillMode,
            List<ClipLayer> clipLayers,
            List<MeshChunk> outChunks)
        {
            bool hasClip = clipLayers != null && clipLayers.Count > 0;

            sc.RawEdges.Clear();
            sc.Splits.Clear();
            sc.SubEdges.Clear();
            sc.XCoords.Clear();
            sc.Active.Clear();

            int groupCount = 1 + (hasClip ? clipLayers.Count : 0);
            if (sc.GroupWindings.Length < groupCount)
            {
                sc.GroupWindings = new int[groupCount];
                sc.GroupModes = new FillMode[groupCount];
            }
            sc.GroupModes[0] = subjectFillMode;

            AddContoursAsEdges(subjectContours, 0, sc.RawEdges);
            if (sc.RawEdges.Count == 0)
                return;

            if (hasClip)
            {
                for (int c = 0; c < clipLayers.Count; c++)
                {
                    sc.GroupModes[c + 1] = clipLayers[c].FillMode;
                    int before = sc.RawEdges.Count;
                    AddContoursAsEdges(clipLayers[c].Contours, c + 1, sc.RawEdges);
                    if (sc.RawEdges.Count == before)
                        return; // Empty clip region => empty intersection
                }
            }

            // 1. Find all segment-segment intersections using X-interval sweep pruning
            FindIntersections(sc);

            // 2. Split raw edges at intersection parameters into non-crossing sub-edges
            BuildSubEdges(sc);
            if (sc.SubEdges.Count == 0)
                return;

            // 3. Collect and deduplicate unique X coordinates
            sc.XCoords.Clear();
            for (int i = 0; i < sc.SubEdges.Count; i++)
            {
                sc.XCoords.Add(sc.SubEdges[i].X0);
                sc.XCoords.Add(sc.SubEdges[i].X1);
            }
            sc.XCoords.Sort();

            int uniqueX = 0;
            const double xEps = 1e-6;
            for (int i = 0; i < sc.XCoords.Count; i++)
            {
                double x = sc.XCoords[i];
                if (uniqueX == 0 || x - sc.XCoords[uniqueX - 1] > xEps)
                {
                    sc.XCoords[uniqueX++] = x;
                }
            }
            if (uniqueX < 2)
                return;

            // Sort sub-edges by X0 for incremental sweep
            sc.SubEdges.Sort((a, b) => a.X0.CompareTo(b.X0));

            // 4. Sweep vertical slabs [xL, xR]
            int nextSubEdge = 0;
            int subCount = sc.SubEdges.Count;

            for (int xi = 0; xi < uniqueX - 1; xi++)
            {
                double xL = sc.XCoords[xi];
                double xR = sc.XCoords[xi + 1];
                if (xR - xL <= xEps)
                    continue;
                double xMid = 0.5 * (xL + xR);

                // Remove active edges that ended at or before xL
                for (int a = sc.Active.Count - 1; a >= 0; a--)
                {
                    if (sc.Active[a].X1 <= xL + xEps)
                        sc.Active.RemoveAt(a);
                }

                // Add newly starting sub-edges
                while (nextSubEdge < subCount && sc.SubEdges[nextSubEdge].X0 <= xL + xEps)
                {
                    RawEdge e = sc.SubEdges[nextSubEdge++];
                    if (e.X1 <= xL + xEps)
                        continue;
                    double invDx = 1.0 / (e.X1 - e.X0);
                    sc.Active.Add(new ActiveEdge
                    {
                        X0 = e.X0,
                        Y0 = e.Y0,
                        X1 = e.X1,
                        Y1 = e.Y1,
                        InvDx = invDx,
                        GroupId = e.GroupId,
                        Dir = e.Dir,
                        Slope = (e.Y1 - e.Y0) * invDx
                    });
                }

                int actCount = sc.Active.Count;
                if (actCount < 2)
                    continue;

                // Evaluate midpoint Y for each active edge
                for (int a = 0; a < actCount; a++)
                {
                    ActiveEdge ae = sc.Active[a];
                    double t = (xMid - ae.X0) * ae.InvDx;
                    ae.MidY = ae.Y0 + t * (ae.Y1 - ae.Y0);
                    sc.Active[a] = ae;
                }

                // Insertion sort active edges by (MidY, Slope) - O(K) since segments don't cross inside slab
                for (int a = 1; a < actCount; a++)
                {
                    ActiveEdge key = sc.Active[a];
                    int b = a - 1;
                    while (b >= 0 && (sc.Active[b].MidY > key.MidY ||
                                     (Math.Abs(sc.Active[b].MidY - key.MidY) <= 1e-9 && sc.Active[b].Slope > key.Slope)))
                    {
                        sc.Active[b + 1] = sc.Active[b];
                        b--;
                    }
                    sc.Active[b + 1] = key;
                }

                // Clear winding counters
                for (int g = 0; g < groupCount; g++)
                    sc.GroupWindings[g] = 0;

                // Walk bottom-to-top and merge consecutive filled intervals
                bool inFilledRun = false;
                double runBotL = 0, runBotR = 0;
                double runTopL = 0, runTopR = 0;

                for (int a = 0; a < actCount - 1; a++)
                {
                    ActiveEdge eBot = sc.Active[a];
                    sc.GroupWindings[eBot.GroupId] += eBot.Dir;

                    ActiveEdge eTop = sc.Active[a + 1];
                    // Skip zero-height intervals between coincident edges
                    if (Math.Abs(eTop.MidY - eBot.MidY) <= 1e-8)
                        continue;

                    bool filled = true;
                    for (int g = 0; g < groupCount; g++)
                    {
                        int w = sc.GroupWindings[g];
                        bool gFilled = sc.GroupModes[g] == FillMode.OddEven ? ((w & 1) != 0) : (w != 0);
                        if (!gFilled)
                        {
                            filled = false;
                            break;
                        }
                    }

                    double bL = EvalY(eBot, xL);
                    double bR = EvalY(eBot, xR);
                    double tL = EvalY(eTop, xL);
                    double tR = EvalY(eTop, xR);

                    if (filled)
                    {
                        if (!inFilledRun)
                        {
                            inFilledRun = true;
                            runBotL = bL;
                            runBotR = bR;
                            runTopL = tL;
                            runTopR = tR;
                        }
                        else
                        {
                            runTopL = tL;
                            runTopR = tR;
                        }
                    }
                    else if (inFilledRun)
                    {
                        EmitTrapezoid(sc, xL, xR, runBotL, runBotR, runTopL, runTopR, outChunks);
                        inFilledRun = false;
                    }
                }

                if (inFilledRun)
                {
                    EmitTrapezoid(sc, xL, xR, runBotL, runBotR, runTopL, runTopR, outChunks);
                }
            }
        }

        private static void FlushCurrentChunk(Scratch sc, List<MeshChunk> outChunks)
        {
            if (sc.OutVerts.Count > 0 && sc.OutIndices.Count > 0)
            {
                outChunks.Add(new MeshChunk
                {
                    Vertices = sc.OutVerts.ToArray(),
                    Indices = sc.OutIndices.ToArray()
                });
            }
            sc.OutVerts.Clear();
            sc.OutIndices.Clear();
            sc.VertMap.Clear();
        }

        private static double EvalY(in ActiveEdge e, double x)
        {
            if (x <= e.X0) return e.Y0;
            if (x >= e.X1) return e.Y1;
            return e.Y0 + (x - e.X0) * e.Slope;
        }

        private static void EmitTrapezoid(
            Scratch sc,
            double xL, double xR,
            double bL, double bR,
            double tL, double tR,
            List<MeshChunk> outChunks)
        {
            if (sc.OutVerts.Count + 4 > MaxChunkVertices)
            {
                FlushCurrentChunk(sc, outChunks);
            }

            ushort iBL = AddVertex(sc, (float)xL, (float)bL);
            ushort iBR = AddVertex(sc, (float)xR, (float)bR);
            ushort iTR = AddVertex(sc, (float)xR, (float)tR);
            ushort iTL = AddVertex(sc, (float)xL, (float)tL);

            bool leftDegenerate = iBL == iTL;
            bool rightDegenerate = iBR == iTR;

            if (leftDegenerate && rightDegenerate)
                return;

            if (leftDegenerate)
            {
                AddTriangle(sc, iBL, iBR, iTR);
            }
            else if (rightDegenerate)
            {
                AddTriangle(sc, iBL, iBR, iTL);
            }
            else
            {
                AddTriangle(sc, iBL, iBR, iTR);
                AddTriangle(sc, iBL, iTR, iTL);
            }
        }

        private static void AddTriangle(Scratch sc, ushort a, ushort b, ushort c)
        {
            if (a == b || b == c || c == a)
                return;
            sc.OutIndices.Add(a);
            sc.OutIndices.Add(b);
            sc.OutIndices.Add(c);
        }

        private static ushort AddVertex(Scratch sc, float x, float y)
        {
            var key = new VertexKey(x, y);
            if (sc.VertMap.TryGetValue(key, out ushort idx))
                return idx;
            ushort newIdx = (ushort)sc.OutVerts.Count;
            sc.OutVerts.Add(new Vector2(x, y));
            sc.VertMap[key] = newIdx;
            return newIdx;
        }

        private static void AddContoursAsEdges(List<List<Vector2>> contours, int groupId, List<RawEdge> edges)
        {
            if (contours == null)
                return;

            const double dxEps = 1e-7;
            for (int c = 0; c < contours.Count; c++)
            {
                var ring = contours[c];
                if (ring == null || ring.Count < 2)
                    continue;

                int n = ring.Count;
                for (int i = 0; i < n; i++)
                {
                    Vector2 a = ring[i];
                    Vector2 b = ring[(i + 1) % n];
                    double dx = b.x - a.x;
                    if (Math.Abs(dx) <= dxEps)
                        continue;

                    if (dx > 0.0)
                    {
                        edges.Add(new RawEdge
                        {
                            X0 = a.x, Y0 = a.y,
                            X1 = b.x, Y1 = b.y,
                            GroupId = groupId,
                            Dir = 1
                        });
                    }
                    else
                    {
                        edges.Add(new RawEdge
                        {
                            X0 = b.x, Y0 = b.y,
                            X1 = a.x, Y1 = a.y,
                            GroupId = groupId,
                            Dir = -1
                        });
                    }
                }
            }
        }

        private static void FindIntersections(Scratch sc)
        {
            int n = sc.RawEdges.Count;
            sc.SortedEdgeIndices.Clear();
            for (int i = 0; i < n; i++)
                sc.SortedEdgeIndices.Add(i);

            sc.SortedEdgeIndices.Sort((ia, ib) => sc.RawEdges[ia].X0.CompareTo(sc.RawEdges[ib].X0));

            sc.IntervalActive.Clear();
            const double eps = 1e-7;

            for (int s = 0; s < n; s++)
            {
                int idxA = sc.SortedEdgeIndices[s];
                RawEdge eA = sc.RawEdges[idxA];
                double minYA = Math.Min(eA.Y0, eA.Y1) - eps;
                double maxYA = Math.Max(eA.Y0, eA.Y1) + eps;

                for (int k = sc.IntervalActive.Count - 1; k >= 0; k--)
                {
                    int idxB = sc.IntervalActive[k];
                    RawEdge eB = sc.RawEdges[idxB];
                    if (eB.X1 < eA.X0 - eps)
                    {
                        sc.IntervalActive.RemoveAt(k);
                        continue;
                    }

                    double minYB = Math.Min(eB.Y0, eB.Y1);
                    double maxYB = Math.Max(eB.Y0, eB.Y1);
                    if (maxYB < minYA || minYB > maxYA)
                        continue;

                    if (SegmentProperIntersection(eA, eB, out double tA, out double tB))
                    {
                        if (tA > 1e-6 && tA < 1.0 - 1e-6)
                            sc.Splits.Add(new SplitParam { EdgeIndex = idxA, T = tA });
                        if (tB > 1e-6 && tB < 1.0 - 1e-6)
                            sc.Splits.Add(new SplitParam { EdgeIndex = idxB, T = tB });
                    }
                }

                sc.IntervalActive.Add(idxA);
            }
        }

        private static bool SegmentProperIntersection(in RawEdge a, in RawEdge b, out double tA, out double tB)
        {
            tA = 0;
            tB = 0;
            double dxA = a.X1 - a.X0;
            double dyA = a.Y1 - a.Y0;
            double dxB = b.X1 - b.X0;
            double dyB = b.Y1 - b.Y0;

            double denom = dxA * dyB - dyA * dxB;
            if (Math.Abs(denom) <= 1e-12)
                return false;

            double rx = b.X0 - a.X0;
            double ry = b.Y0 - a.Y0;
            tA = (rx * dyB - ry * dxB) / denom;
            tB = (rx * dyA - ry * dxA) / denom;

            return tA >= -1e-6 && tA <= 1.0 + 1e-6 && tB >= -1e-6 && tB <= 1.0 + 1e-6;
        }

        private static void BuildSubEdges(Scratch sc)
        {
            if (sc.Splits.Count == 0)
            {
                sc.SubEdges.AddRange(sc.RawEdges);
                return;
            }

            sc.Splits.Sort((a, b) =>
            {
                int cmp = a.EdgeIndex.CompareTo(b.EdgeIndex);
                return cmp != 0 ? cmp : a.T.CompareTo(b.T);
            });

            int splitCursor = 0;
            int splitTotal = sc.Splits.Count;
            int rawTotal = sc.RawEdges.Count;

            for (int eIdx = 0; eIdx < rawTotal; eIdx++)
            {
                RawEdge e = sc.RawEdges[eIdx];
                while (splitCursor < splitTotal && sc.Splits[splitCursor].EdgeIndex < eIdx)
                    splitCursor++;

                if (splitCursor >= splitTotal || sc.Splits[splitCursor].EdgeIndex != eIdx)
                {
                    sc.SubEdges.Add(e);
                    continue;
                }

                sc.SplitTs.Clear();
                while (splitCursor < splitTotal && sc.Splits[splitCursor].EdgeIndex == eIdx)
                {
                    double t = sc.Splits[splitCursor++].T;
                    if (sc.SplitTs.Count == 0 || t - sc.SplitTs[sc.SplitTs.Count - 1] > 1e-6)
                        sc.SplitTs.Add(t);
                }

                double prevX = e.X0;
                double prevY = e.Y0;

                for (int s = 0; s < sc.SplitTs.Count; s++)
                {
                    double t = sc.SplitTs[s];
                    double nx = e.X0 + t * (e.X1 - e.X0);
                    double ny = e.Y0 + t * (e.Y1 - e.Y0);
                    if (nx - prevX > 1e-7)
                    {
                        sc.SubEdges.Add(new RawEdge
                        {
                            X0 = prevX, Y0 = prevY,
                            X1 = nx, Y1 = ny,
                            GroupId = e.GroupId,
                            Dir = e.Dir
                        });
                    }
                    prevX = nx;
                    prevY = ny;
                }

                if (e.X1 - prevX > 1e-7)
                {
                    sc.SubEdges.Add(new RawEdge
                    {
                        X0 = prevX, Y0 = prevY,
                        X1 = e.X1, Y1 = e.Y1,
                        GroupId = e.GroupId,
                        Dir = e.Dir
                    });
                }
            }
        }
    }
}
