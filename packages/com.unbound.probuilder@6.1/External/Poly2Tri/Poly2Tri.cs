using System;
using System.Collections.Generic;

namespace UnityEngine.ProBuilder.Poly2Tri
{
    internal class TriangulationPoint
    {
        public double X;
        public double Y;
        public int Index;

        public float Xf => (float)X;
        public float Yf => (float)Y;

        public TriangulationPoint(double x, double y, int index = -1)
        {
            X = x;
            Y = y;
            Index = index;
        }
    }

    internal class PolygonPoint : TriangulationPoint
    {
        public PolygonPoint(double x, double y, int index = -1) : base(x, y, index) { }
    }

    internal class DelaunayTriangle
    {
        public readonly TriangulationPoint[] Points = new TriangulationPoint[3];

        public DelaunayTriangle(TriangulationPoint p1, TriangulationPoint p2, TriangulationPoint p3)
        {
            Points[0] = p1;
            Points[1] = p2;
            Points[2] = p3;
        }
    }

    internal class Polygon
    {
        public List<TriangulationPoint> Points { get; }
        public List<Polygon> Holes { get; } = new List<Polygon>();
        public List<DelaunayTriangle> Triangles { get; } = new List<DelaunayTriangle>();

        public Polygon(IList<PolygonPoint> points)
        {
            Points = new List<TriangulationPoint>(points.Count);
            for (int i = 0; i < points.Count; i++)
                Points.Add(points[i]);
        }

        public Polygon(IEnumerable<PolygonPoint> points)
        {
            Points = new List<TriangulationPoint>();
            foreach (var p in points)
                Points.Add(p);
        }

        public void AddHole(Polygon hole)
        {
            if (hole != null && hole.Points.Count >= 3)
                Holes.Add(hole);
        }
    }

    /// <summary>
    /// Clean-room 2D polygon triangulator supporting arbitrary simple concave polygons and holes
    /// via hole-bridging (David Eberly's algorithm) + robust ear-clipping.
    /// </summary>
    internal static class P2T
    {
        public static void Triangulate(Polygon poly)
        {
            poly.Triangles.Clear();
            if (poly.Points == null || poly.Points.Count < 3)
                return;

            // Ensure outer contour is CCW (positive signed area)
            var ring = new List<TriangulationPoint>(poly.Points);
            RemoveConsecutiveDuplicates(ring);
            if (ring.Count < 3) return;

            bool reversedOuter = SignedArea(ring) < 0.0;
            if (reversedOuter)
                ring.Reverse();

            // Bridge holes (sorted by rightmost X descending so inner holes never block earlier bridges)
            if (poly.Holes.Count > 0)
            {
                var holesWithMax = new List<(List<TriangulationPoint> pts, int rightIdx, double maxX)>(poly.Holes.Count);
                for (int h = 0; h < poly.Holes.Count; h++)
                {
                    var hpts = new List<TriangulationPoint>(poly.Holes[h].Points);
                    RemoveConsecutiveDuplicates(hpts);
                    if (hpts.Count < 3) continue;
                    // Holes must be CW (negative signed area)
                    if (SignedArea(hpts) > 0.0)
                        hpts.Reverse();
                    int rIdx = 0;
                    double mx = hpts[0].X;
                    for (int i = 1; i < hpts.Count; i++)
                    {
                        if (hpts[i].X > mx) { mx = hpts[i].X; rIdx = i; }
                    }
                    holesWithMax.Add((hpts, rIdx, mx));
                }

                holesWithMax.Sort((a, b) => b.maxX.CompareTo(a.maxX));
                foreach (var hole in holesWithMax)
                    ring = BridgeHole(ring, hole.pts, hole.rightIdx);
            }

            // Ear-clipping on the simple CCW ring
            var indices = new List<int>(ring.Count);
            for (int i = 0; i < ring.Count; i++)
                indices.Add(i);

            int guard = ring.Count * ring.Count + 16;
            while (indices.Count > 3 && guard-- > 0)
            {
                int earPos = -1;
                double bestScore = -1.0;

                int n = indices.Count;
                for (int i = 0; i < n; i++)
                {
                    int prev = indices[(i + n - 1) % n];
                    int curr = indices[i];
                    int next = indices[(i + 1) % n];

                    var a = ring[prev];
                    var b = ring[curr];
                    var c = ring[next];

                    double cross = Cross(a, b, c);
                    if (cross <= 1e-12)
                        continue;

                    bool hasPointInside = false;
                    for (int j = 0; j < n; j++)
                    {
                        int vi = indices[j];
                        if (vi == prev || vi == curr || vi == next) continue;
                        var p = ring[vi];
                        if (SamePos(p, a) || SamePos(p, b) || SamePos(p, c)) continue;
                        if (PointInTriangle(p, a, b, c))
                        {
                            hasPointInside = true;
                            break;
                        }
                    }

                    if (!hasPointInside)
                    {
                        // Prefer well-shaped ears (larger min-angle proxy: area / perimeter^2)
                        double perim = Dist(a, b) + Dist(b, c) + Dist(c, a);
                        double score = perim > 1e-12 ? cross / (perim * perim) : 0.0;
                        if (score > bestScore)
                        {
                            bestScore = score;
                            earPos = i;
                        }
                    }
                }

                if (earPos < 0)
                {
                    // Fallback: clip any convex or collinear ear to guarantee termination on near-degenerate polygons
                    for (int i = 0; i < n; i++)
                    {
                        var a = ring[indices[(i + n - 1) % n]];
                        var b = ring[indices[i]];
                        var c = ring[indices[(i + 1) % n]];
                        if (Cross(a, b, c) >= -1e-9)
                        {
                            earPos = i;
                            break;
                        }
                    }
                    if (earPos < 0) earPos = 0;
                }

                int pIdx = indices[(earPos + n - 1) % n];
                int cIdx = indices[earPos];
                int nIdx = indices[(earPos + 1) % n];
                EmitTriangle(poly, ring[pIdx], ring[cIdx], ring[nIdx], reversedOuter);
                indices.RemoveAt(earPos);
            }

            if (indices.Count == 3)
                EmitTriangle(poly, ring[indices[0]], ring[indices[1]], ring[indices[2]], reversedOuter);
        }

        private static void EmitTriangle(Polygon poly, TriangulationPoint a, TriangulationPoint b, TriangulationPoint c, bool reversed)
        {
            if (System.Math.Abs(Cross(a, b, c)) < 1e-12)
                return;
            if (reversed)
                poly.Triangles.Add(new DelaunayTriangle(a, c, b));
            else
                poly.Triangles.Add(new DelaunayTriangle(a, b, c));
        }

        private static List<TriangulationPoint> BridgeHole(List<TriangulationPoint> outer, List<TriangulationPoint> hole, int holeRightIdx)
        {
            var m = hole[holeRightIdx];
            int n = outer.Count;

            // Cast +X ray from M to find closest intersection with outer ring edges
            double bestX = double.PositiveInfinity;
            int bestEdgeStart = -1;
            int exactVertex = -1;

            for (int i = 0; i < n; i++)
            {
                var p0 = outer[i];
                var p1 = outer[(i + 1) % n];

                if (System.Math.Abs(p0.Y - m.Y) < 1e-10 && p0.X >= m.X && p0.X < bestX)
                {
                    bestX = p0.X;
                    exactVertex = i;
                    bestEdgeStart = -1;
                }

                if ((p0.Y <= m.Y && p1.Y > m.Y) || (p1.Y <= m.Y && p0.Y > m.Y))
                {
                    double t = (m.Y - p0.Y) / (p1.Y - p0.Y);
                    double ix = p0.X + t * (p1.X - p0.X);
                    if (ix >= m.X && ix < bestX)
                    {
                        bestX = ix;
                        bestEdgeStart = i;
                        exactVertex = -1;
                    }
                }
            }

            int bridgeIdx = exactVertex;
            if (bridgeIdx < 0 && bestEdgeStart >= 0)
            {
                int i0 = bestEdgeStart;
                int i1 = (bestEdgeStart + 1) % n;
                var p = outer[i0].X >= outer[i1].X ? outer[i0] : outer[i1];
                int pIndex = outer[i0].X >= outer[i1].X ? i0 : i1;
                var iPt = new TriangulationPoint(bestX, m.Y);

                // Check reflex vertices inside triangle (M, I, P)
                bridgeIdx = pIndex;
                double minAngle = double.PositiveInfinity;
                double minDistSq = double.PositiveInfinity;
                for (int i = 0; i < n; i++)
                {
                    if (i == pIndex) continue;
                    var v = outer[i];
                    if (v.X < m.X) continue;
                    if (PointInTriangle(v, m, iPt, p))
                    {
                        double dx = v.X - m.X;
                        double dy = System.Math.Abs(v.Y - m.Y);
                        double ang = System.Math.Atan2(dy, dx);
                        double dSq = dx * dx + dy * dy;
                        if (ang < minAngle - 1e-10 || (System.Math.Abs(ang - minAngle) <= 1e-10 && dSq < minDistSq))
                        {
                            minAngle = ang;
                            minDistSq = dSq;
                            bridgeIdx = i;
                        }
                    }
                }
            }

            if (bridgeIdx < 0)
            {
                // Fallback: closest vertex on outer ring
                double bestD = double.PositiveInfinity;
                bridgeIdx = 0;
                for (int i = 0; i < n; i++)
                {
                    double dx = outer[i].X - m.X;
                    double dy = outer[i].Y - m.Y;
                    double d = dx * dx + dy * dy;
                    if (d < bestD) { bestD = d; bridgeIdx = i; }
                }
            }

            var merged = new List<TriangulationPoint>(outer.Count + hole.Count + 2);
            for (int i = 0; i <= bridgeIdx; i++)
                merged.Add(outer[i]);
            for (int i = 0; i < hole.Count; i++)
                merged.Add(hole[(holeRightIdx + i) % hole.Count]);
            merged.Add(hole[holeRightIdx]);
            merged.Add(outer[bridgeIdx]);
            for (int i = bridgeIdx + 1; i < outer.Count; i++)
                merged.Add(outer[i]);
            return merged;
        }

        private static void RemoveConsecutiveDuplicates(List<TriangulationPoint> pts)
        {
            for (int i = pts.Count - 1; i >= 0 && pts.Count > 2; i--)
            {
                var a = pts[i];
                var b = pts[(i + 1) % pts.Count];
                if (SamePos(a, b))
                    pts.RemoveAt(i);
            }
        }

        private static bool SamePos(TriangulationPoint a, TriangulationPoint b)
        {
            double dx = a.X - b.X;
            double dy = a.Y - b.Y;
            return dx * dx + dy * dy < 1e-16;
        }

        private static double SignedArea(List<TriangulationPoint> pts)
        {
            double area = 0.0;
            int n = pts.Count;
            for (int i = 0; i < n; i++)
            {
                var a = pts[i];
                var b = pts[(i + 1) % n];
                area += a.X * b.Y - b.X * a.Y;
            }
            return area * 0.5;
        }

        private static double Cross(TriangulationPoint a, TriangulationPoint b, TriangulationPoint c)
        {
            return (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
        }

        private static double Dist(TriangulationPoint a, TriangulationPoint b)
        {
            double dx = b.X - a.X;
            double dy = b.Y - a.Y;
            return System.Math.Sqrt(dx * dx + dy * dy);
        }

        private static bool PointInTriangle(TriangulationPoint p, TriangulationPoint a, TriangulationPoint b, TriangulationPoint c)
        {
            double c1 = Cross(a, b, p);
            double c2 = Cross(b, c, p);
            double c3 = Cross(c, a, p);
            bool hasNeg = (c1 < -1e-12) || (c2 < -1e-12) || (c3 < -1e-12);
            bool hasPos = (c1 > 1e-12) || (c2 > 1e-12) || (c3 > 1e-12);
            return !(hasNeg && hasPos);
        }
    }
}
