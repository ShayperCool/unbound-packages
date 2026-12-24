// Clean-room Unbound VectorGraphics Core Math & Scene Traversal (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.VectorGraphics
{
    public static partial class VectorUtils
    {
        public static readonly float Epsilon = 0.000001f;

        public enum Alignment
        {
            Center = 0,
            TopLeft = 1,
            TopCenter = 2,
            TopRight = 3,
            LeftCenter = 4,
            RightCenter = 5,
            BottomLeft = 6,
            BottomCenter = 7,
            BottomRight = 8,
            Custom = 9,
            SVGOrigin = 10
        }

        public class Geometry
        {
            public Vector2[] Vertices;
            public ushort[] Indices;
            public Vector2[] UVs;
            public Color Color;
            public Matrix2D WorldTransform;
            public IFill Fill;
            public Matrix2D FillTransform;
            public int SettingIndex;
            public Rect UnclippedBounds;

            public Geometry()
            {
                WorldTransform = Matrix2D.identity;
                FillTransform = Matrix2D.identity;
                Color = Color.white;
            }
        }

        public struct PackRectItem
        {
            public Vector2 Position;
            public Vector2 Size;
            public bool Rotated;
            public IFill Fill;
        }

        public struct SceneNodeWorldTransform
        {
            public SceneNode Node;
            public SceneNode Parent;
            public Matrix2D WorldTransform;
            public float WorldOpacity;
        }

        public struct TessellationOptions
        {
            public float StepDistance { get; set; }
            public float MaxCordDeviation { get; set; }
            public float MaxTanAngleDeviation { get; set; }
            public float SamplingStepSize { get; set; }
        }

        public class TextureAtlas
        {
            public Texture2D Texture { get; set; }
            public List<PackRectItem> Entries { get; set; }

            public TextureAtlas()
            {
                Entries = new List<PackRectItem>();
            }
        }

        public static BezierSegment MakeLine(Vector2 from, Vector2 to)
        {
            Vector2 d = to - from;
            return new BezierSegment
            {
                P0 = from,
                P1 = from + d * (1f / 3f),
                P2 = from + d * (2f / 3f),
                P3 = to
            };
        }

        public static BezierPathSegment[] MakePathLine(Vector2 from, Vector2 to)
        {
            Vector2 d = to - from;
            return new[]
            {
                new BezierPathSegment
                {
                    P0 = from,
                    P1 = from + d * (1f / 3f),
                    P2 = from + d * (2f / 3f)
                },
                new BezierPathSegment { P0 = to }
            };
        }

        public static BezierSegment QuadraticToCubic(Vector2 p0, Vector2 p1, Vector2 p2)
        {
            const float twoThirds = 2f / 3f;
            return new BezierSegment
            {
                P0 = p0,
                P1 = p0 + (p1 - p0) * twoThirds,
                P2 = p2 + (p1 - p2) * twoThirds,
                P3 = p2
            };
        }

        public static BezierPathSegment[] MakeArc(Vector2 center, float startAngleRads, float sweepAngleRads, float radius)
        {
            if (Mathf.Abs(sweepAngleRads) <= Epsilon || radius <= 0f)
            {
                var p = new Vector2(center.x + Mathf.Cos(startAngleRads) * radius, center.y + Mathf.Sin(startAngleRads) * radius);
                return new[] { new BezierPathSegment { P0 = p, P1 = p, P2 = p } };
            }

            int count = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(sweepAngleRads) / (Mathf.PI * 0.5f)));
            float step = sweepAngleRads / count;
            float k = (4f / 3f) * Mathf.Tan(step * 0.25f);

            var result = new BezierPathSegment[count + 1];
            float angle = startAngleRads;
            for (int i = 0; i < count; i++)
            {
                float nextAngle = startAngleRads + step * (i + 1);
                float c0 = Mathf.Cos(angle);
                float s0 = Mathf.Sin(angle);
                float c1 = Mathf.Cos(nextAngle);
                float s1 = Mathf.Sin(nextAngle);

                var p0 = new Vector2(center.x + radius * c0, center.y + radius * s0);
                var p3 = new Vector2(center.x + radius * c1, center.y + radius * s1);
                var p1 = new Vector2(p0.x - radius * k * s0, p0.y + radius * k * c0);
                var p2 = new Vector2(p3.x + radius * k * s1, p3.y - radius * k * c1);

                result[i] = new BezierPathSegment { P0 = p0, P1 = p1, P2 = p2 };
                angle = nextAngle;
            }

            float endAngle = startAngleRads + sweepAngleRads;
            var endPt = new Vector2(center.x + radius * Mathf.Cos(endAngle), center.y + radius * Mathf.Sin(endAngle));
            result[count] = new BezierPathSegment { P0 = endPt };
            return result;
        }

        public static BezierSegment FlipSegment(BezierSegment segment)
        {
            return new BezierSegment
            {
                P0 = segment.P3,
                P1 = segment.P2,
                P2 = segment.P1,
                P3 = segment.P0
            };
        }

        public static void SplitSegment(BezierSegment segment, float t, out BezierSegment b1, out BezierSegment b2)
        {
            Vector2 p01 = Vector2.LerpUnclamped(segment.P0, segment.P1, t);
            Vector2 p12 = Vector2.LerpUnclamped(segment.P1, segment.P2, t);
            Vector2 p23 = Vector2.LerpUnclamped(segment.P2, segment.P3, t);
            Vector2 p012 = Vector2.LerpUnclamped(p01, p12, t);
            Vector2 p123 = Vector2.LerpUnclamped(p12, p23, t);
            Vector2 mid = Vector2.LerpUnclamped(p012, p123, t);

            b1.P0 = segment.P0;
            b1.P1 = p01;
            b1.P2 = p012;
            b1.P3 = mid;

            b2.P0 = mid;
            b2.P1 = p123;
            b2.P2 = p23;
            b2.P3 = segment.P3;
        }

        public static Vector2 Eval(BezierSegment segment, float t)
        {
            float u = 1f - t;
            float u2 = u * u;
            float t2 = t * t;
            float a = u2 * u;
            float b = 3f * u2 * t;
            float c = 3f * u * t2;
            float d = t2 * t;
            return new Vector2(
                a * segment.P0.x + b * segment.P1.x + c * segment.P2.x + d * segment.P3.x,
                a * segment.P0.y + b * segment.P1.y + c * segment.P2.y + d * segment.P3.y);
        }

        public static Vector2 EvalTangent(BezierSegment segment, float t)
        {
            float u = 1f - t;
            float a = 3f * u * u;
            float b = 6f * u * t;
            float c = 3f * t * t;
            float dx = a * (segment.P1.x - segment.P0.x) + b * (segment.P2.x - segment.P1.x) + c * (segment.P3.x - segment.P2.x);
            float dy = a * (segment.P1.y - segment.P0.y) + b * (segment.P2.y - segment.P1.y) + c * (segment.P3.y - segment.P2.y);

            float sqrLen = dx * dx + dy * dy;
            if (sqrLen <= Epsilon * Epsilon)
            {
                if (t <= 0.5f)
                {
                    dx = segment.P2.x - segment.P0.x;
                    dy = segment.P2.y - segment.P0.y;
                    sqrLen = dx * dx + dy * dy;
                }
                else
                {
                    dx = segment.P3.x - segment.P1.x;
                    dy = segment.P3.y - segment.P1.y;
                    sqrLen = dx * dx + dy * dy;
                }

                if (sqrLen <= Epsilon * Epsilon)
                {
                    dx = segment.P3.x - segment.P0.x;
                    dy = segment.P3.y - segment.P0.y;
                    sqrLen = dx * dx + dy * dy;
                }
            }

            if (sqrLen <= 1e-12f)
                return Vector2.zero;

            float invLen = 1f / Mathf.Sqrt(sqrLen);
            return new Vector2(dx * invLen, dy * invLen);
        }

        public static Vector2 EvalNormal(BezierSegment segment, float t)
        {
            Vector2 tan = EvalTangent(segment, t);
            return new Vector2(-tan.y, tan.x);
        }

        public static Vector2 EvalFull(BezierSegment segment, float t, out Vector2 tangent)
        {
            tangent = EvalTangent(segment, t);
            return Eval(segment, t);
        }

        public static Vector2 EvalFull(BezierSegment segment, float t, out Vector2 tangent, out Vector2 normal)
        {
            tangent = EvalTangent(segment, t);
            normal = new Vector2(-tangent.y, tangent.x);
            return Eval(segment, t);
        }

        public static float SegmentLength(BezierSegment segment, float precision = 0.001f)
        {
            return SegmentLengthRecursive(segment, Mathf.Max(1e-5f, precision), 0);
        }

        private static float SegmentLengthRecursive(BezierSegment s, float precision, int depth)
        {
            float chord = Vector2.Distance(s.P0, s.P3);
            float poly = Vector2.Distance(s.P0, s.P1) + Vector2.Distance(s.P1, s.P2) + Vector2.Distance(s.P2, s.P3);
            if (poly - chord <= precision || depth >= 10)
            {
                return 0.5f * (chord + poly);
            }

            SplitSegment(s, 0.5f, out var left, out var right);
            return SegmentLengthRecursive(left, precision * 0.5f, depth + 1) +
                   SegmentLengthRecursive(right, precision * 0.5f, depth + 1);
        }

        public static float SegmentsLength(IList<BezierPathSegment> segments, bool closed, float precision = 0.001f)
        {
            if (segments == null || segments.Count == 0)
                return 0f;

            int segCount = SegmentCountInPath(segments, closed);
            if (segCount == 0)
                return 0f;

            float total = 0f;
            for (int i = 0; i < segCount; i++)
            {
                total += SegmentLength(PathSegmentAtIndex(segments, i), precision);
            }
            return total;
        }

        public static float[] SegmentsLengths(IList<BezierPathSegment> segments, bool closed, float precision = 0.001f)
        {
            if (segments == null || segments.Count == 0)
                return Array.Empty<float>();

            int segCount = SegmentCountInPath(segments, closed);
            if (segCount == 0)
                return Array.Empty<float>();

            var lengths = new float[segCount];
            for (int i = 0; i < segCount; i++)
            {
                lengths[i] = SegmentLength(PathSegmentAtIndex(segments, i), precision);
            }
            return lengths;
        }

        internal static int SegmentCountInPath(IList<BezierPathSegment> segments, bool closed)
        {
            if (segments == null || segments.Count == 0)
                return 0;
            if (!closed)
                return segments.Count < 2 ? 0 : segments.Count - 1;
            if (segments.Count == 1)
                return 1;
            return PathEndsPerfectlyMatch(segments) ? segments.Count - 1 : segments.Count;
        }

        public static bool PathEndsPerfectlyMatch(IList<BezierPathSegment> path)
        {
            if (path == null || path.Count < 2)
                return false;
            Vector2 diff = path[0].P0 - path[path.Count - 1].P0;
            return diff.sqrMagnitude <= Epsilon;
        }

        public static BezierSegment PathSegmentAtIndex(IList<BezierPathSegment> path, int index)
        {
            if (path == null || path.Count == 0)
                throw new ArgumentException("Path must contain at least one segment.");
            int nextIndex = (index + 1) % path.Count;
            BezierPathSegment s = path[index];
            return new BezierSegment
            {
                P0 = s.P0,
                P1 = s.P1,
                P2 = s.P2,
                P3 = path[nextIndex].P0
            };
        }

        public static IEnumerable<BezierSegment> SegmentsInPath(IEnumerable<BezierPathSegment> segments, bool closed = false)
        {
            if (segments == null)
                yield break;

            if (segments is IList<BezierPathSegment> list)
            {
                int count = SegmentCountInPath(list, closed);
                for (int i = 0; i < count; i++)
                {
                    yield return PathSegmentAtIndex(list, i);
                }
                yield break;
            }

            var materialized = new List<BezierPathSegment>(segments);
            int mCount = SegmentCountInPath(materialized, closed);
            for (int i = 0; i < mCount; i++)
            {
                yield return PathSegmentAtIndex(materialized, i);
            }
        }

        public static BezierPathSegment[] BezierSegmentToPath(BezierSegment segment)
        {
            return new[]
            {
                new BezierPathSegment { P0 = segment.P0, P1 = segment.P1, P2 = segment.P2 },
                new BezierPathSegment { P0 = segment.P3 }
            };
        }

        public static BezierPathSegment[] BezierSegmentsToPath(BezierSegment[] segments)
        {
            if (segments == null || segments.Length == 0)
                return Array.Empty<BezierPathSegment>();

            var path = new BezierPathSegment[segments.Length + 1];
            for (int i = 0; i < segments.Length; i++)
            {
                path[i] = new BezierPathSegment
                {
                    P0 = segments[i].P0,
                    P1 = segments[i].P1,
                    P2 = segments[i].P2
                };
            }
            path[segments.Length] = new BezierPathSegment { P0 = segments[segments.Length - 1].P3 };
            return path;
        }

        public static BezierSegment TransformSegment(BezierSegment segment, Matrix2D matrix)
        {
            return new BezierSegment
            {
                P0 = matrix.MultiplyPoint(segment.P0),
                P1 = matrix.MultiplyPoint(segment.P1),
                P2 = matrix.MultiplyPoint(segment.P2),
                P3 = matrix.MultiplyPoint(segment.P3)
            };
        }

        public static BezierSegment TransformSegment(BezierSegment segment, Vector2 translation, float rotation, Vector2 scaling)
        {
            Matrix2D m = Matrix2D.Translate(translation) * Matrix2D.RotateRH(rotation) * Matrix2D.Scale(scaling);
            return TransformSegment(segment, m);
        }

        public static BezierPathSegment[] TransformBezierPath(BezierPathSegment[] path, Matrix2D matrix)
        {
            if (path == null)
                return null;
            var result = new BezierPathSegment[path.Length];
            for (int i = 0; i < path.Length; i++)
            {
                result[i] = new BezierPathSegment
                {
                    P0 = matrix.MultiplyPoint(path[i].P0),
                    P1 = matrix.MultiplyPoint(path[i].P1),
                    P2 = matrix.MultiplyPoint(path[i].P2)
                };
            }
            return result;
        }

        public static BezierPathSegment[] TransformBezierPath(BezierPathSegment[] path, Vector2 translation, float rotation, Vector2 scaling)
        {
            Matrix2D m = Matrix2D.Translate(translation) * Matrix2D.RotateRH(rotation) * Matrix2D.Scale(scaling);
            return TransformBezierPath(path, m);
        }

        public static void Bounds(BezierSegment segment, out Vector2 min, out Vector2 max)
        {
            float minX = Mathf.Min(segment.P0.x, segment.P3.x);
            float maxX = Mathf.Max(segment.P0.x, segment.P3.x);
            float minY = Mathf.Min(segment.P0.y, segment.P3.y);
            float maxY = Mathf.Max(segment.P0.y, segment.P3.y);

            ExpandAxisBounds(segment.P0.x, segment.P1.x, segment.P2.x, segment.P3.x, ref minX, ref maxX);
            ExpandAxisBounds(segment.P0.y, segment.P1.y, segment.P2.y, segment.P3.y, ref minY, ref maxY);

            min = new Vector2(minX, minY);
            max = new Vector2(maxX, maxY);
        }

        private static void ExpandAxisBounds(float p0, float p1, float p2, float p3, ref float minVal, ref float maxVal)
        {
            // Derivative of cubic Bezier divided by 3: a*t^2 + b*t + c = 0
            float a = -p0 + 3f * p1 - 3f * p2 + p3;
            float b = 2f * (p0 - 2f * p1 + p2);
            float c = p1 - p0;

            if (Mathf.Abs(a) < 1e-8f)
            {
                if (Mathf.Abs(b) > 1e-8f)
                {
                    float t = -c / b;
                    if (t > 0f && t < 1f)
                    {
                        float v = EvalAxis(p0, p1, p2, p3, t);
                        if (v < minVal) minVal = v;
                        if (v > maxVal) maxVal = v;
                    }
                }
                return;
            }

            float disc = b * b - 4f * a * c;
            if (disc < 0f)
                return;

            float sqrtDisc = Mathf.Sqrt(disc);
            float inv2a = 0.5f / a;
            float t1 = (-b - sqrtDisc) * inv2a;
            float t2 = (-b + sqrtDisc) * inv2a;

            if (t1 > 0f && t1 < 1f)
            {
                float v = EvalAxis(p0, p1, p2, p3, t1);
                if (v < minVal) minVal = v;
                if (v > maxVal) maxVal = v;
            }
            if (t2 > 0f && t2 < 1f)
            {
                float v = EvalAxis(p0, p1, p2, p3, t2);
                if (v < minVal) minVal = v;
                if (v > maxVal) maxVal = v;
            }
        }

        private static float EvalAxis(float p0, float p1, float p2, float p3, float t)
        {
            float u = 1f - t;
            return u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
        }

        public static Rect Bounds(BezierPathSegment[] path)
        {
            if (path == null || path.Length == 0)
                return Rect.zero;
            if (path.Length == 1)
                return new Rect(path[0].P0.x, path[0].P0.y, 0f, 0f);

            float minX = float.PositiveInfinity;
            float minY = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float maxY = float.NegativeInfinity;

            for (int i = 0; i < path.Length - 1; i++)
            {
                Bounds(PathSegmentAtIndex(path, i), out var bMin, out var bMax);
                if (bMin.x < minX) minX = bMin.x;
                if (bMin.y < minY) minY = bMin.y;
                if (bMax.x > maxX) maxX = bMax.x;
                if (bMax.y > maxY) maxY = bMax.y;
            }

            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        public static Rect Bounds(IEnumerable<Vector2> vertices)
        {
            if (vertices == null)
                return Rect.zero;

            float minX = float.PositiveInfinity;
            float minY = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float maxY = float.NegativeInfinity;
            bool any = false;

            if (vertices is IList<Vector2> list)
            {
                int count = list.Count;
                if (count == 0) return Rect.zero;
                for (int i = 0; i < count; i++)
                {
                    Vector2 v = list[i];
                    if (v.x < minX) minX = v.x;
                    if (v.y < minY) minY = v.y;
                    if (v.x > maxX) maxX = v.x;
                    if (v.y > maxY) maxY = v.y;
                }
                return Rect.MinMaxRect(minX, minY, maxX, maxY);
            }

            foreach (Vector2 v in vertices)
            {
                any = true;
                if (v.x < minX) minX = v.x;
                if (v.y < minY) minY = v.y;
                if (v.x > maxX) maxX = v.x;
                if (v.y > maxY) maxY = v.y;
            }

            return any ? Rect.MinMaxRect(minX, minY, maxX, maxY) : Rect.zero;
        }

        public static Vector2 IntersectLines(Vector2 line1Pt1, Vector2 line1Pt2, Vector2 line2Pt1, Vector2 line2Pt2)
        {
            float dx1 = line1Pt2.x - line1Pt1.x;
            float dy1 = line1Pt2.y - line1Pt1.y;
            float dx2 = line2Pt2.x - line2Pt1.x;
            float dy2 = line2Pt2.y - line2Pt1.y;
            float denom = dx1 * dy2 - dy1 * dx2;
            if (Mathf.Abs(denom) <= Epsilon)
            {
                return new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            }

            float diffX = line2Pt1.x - line1Pt1.x;
            float diffY = line2Pt1.y - line1Pt1.y;
            float t = (diffX * dy2 - diffY * dx2) / denom;
            return new Vector2(line1Pt1.x + t * dx1, line1Pt1.y + t * dy1);
        }

        public static Vector2 IntersectLineSegments(Vector2 line1Pt1, Vector2 line1Pt2, Vector2 line2Pt1, Vector2 line2Pt2)
        {
            float dx1 = line1Pt2.x - line1Pt1.x;
            float dy1 = line1Pt2.y - line1Pt1.y;
            float dx2 = line2Pt2.x - line2Pt1.x;
            float dy2 = line2Pt2.y - line2Pt1.y;
            float denom = dx1 * dy2 - dy1 * dx2;
            if (Mathf.Abs(denom) <= Epsilon)
            {
                return new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            }

            float diffX = line2Pt1.x - line1Pt1.x;
            float diffY = line2Pt1.y - line1Pt1.y;
            float t = (diffX * dy2 - diffY * dx2) / denom;
            float u = (diffX * dy1 - diffY * dx1) / denom;
            if (t >= -Epsilon && t <= 1f + Epsilon && u >= -Epsilon && u <= 1f + Epsilon)
            {
                return new Vector2(line1Pt1.x + t * dx1, line1Pt1.y + t * dy1);
            }

            return new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        }

        public static float[] FindBezierLineIntersections(BezierSegment segment, Vector2 p0, Vector2 p1)
        {
            double dx = p1.x - p0.x;
            double dy = p1.y - p0.y;
            double lenSq = dx * dx + dy * dy;
            if (lenSq < 1e-12)
                return Array.Empty<float>();

            // Line normal n = (-dy, dx); signed distance f(t) = dot(B(t) - p0, n) = 0
            double nx = -dy;
            double ny = dx;

            double f0 = (segment.P0.x - p0.x) * nx + (segment.P0.y - p0.y) * ny;
            double f1 = (segment.P1.x - p0.x) * nx + (segment.P1.y - p0.y) * ny;
            double f2 = (segment.P2.x - p0.x) * nx + (segment.P2.y - p0.y) * ny;
            double f3 = (segment.P3.x - p0.x) * nx + (segment.P3.y - p0.y) * ny;

            // Convert Bernstein basis to power basis: A*t^3 + B*t^2 + C*t + D = 0
            double A = -f0 + 3.0 * f1 - 3.0 * f2 + f3;
            double B = 3.0 * f0 - 6.0 * f1 + 3.0 * f2;
            double C = -3.0 * f0 + 3.0 * f1;
            double D = f0;

            Span<double> rawRoots = stackalloc double[3];
            int count = SolveCubic(A, B, C, D, rawRoots);

            // Filter to [0, 1], sort, and deduplicate
            Span<float> valid = stackalloc float[3];
            int validCount = 0;
            for (int i = 0; i < count; i++)
            {
                double r = rawRoots[i];
                if (r >= -1e-5 && r <= 1.0 + 1e-5)
                {
                    float clamped = (float)Math.Clamp(r, 0.0, 1.0);
                    bool dup = false;
                    for (int j = 0; j < validCount; j++)
                    {
                        if (Mathf.Abs(valid[j] - clamped) < 1e-4f)
                        {
                            dup = true;
                            break;
                        }
                    }
                    if (!dup)
                        valid[validCount++] = clamped;
                }
            }

            // Simple sort (at most 3 items)
            for (int i = 0; i < validCount; i++)
            {
                for (int j = i + 1; j < validCount; j++)
                {
                    if (valid[j] < valid[i])
                    {
                        float tmp = valid[i];
                        valid[i] = valid[j];
                        valid[j] = tmp;
                    }
                }
            }

            if (validCount == 0)
                return Array.Empty<float>();
            var res = new float[validCount];
            for (int i = 0; i < validCount; i++)
                res[i] = valid[i];
            return res;
        }

        private static int SolveCubic(double a, double b, double c, double d, Span<double> roots)
        {
            if (Math.Abs(a) < 1e-10)
            {
                if (Math.Abs(b) < 1e-10)
                {
                    if (Math.Abs(c) < 1e-10)
                        return 0;
                    roots[0] = -d / c;
                    return 1;
                }

                double disc2 = c * c - 4.0 * b * d;
                if (disc2 < -1e-12)
                    return 0;
                if (disc2 <= 1e-12)
                {
                    roots[0] = -c / (2.0 * b);
                    return 1;
                }
                double sd = Math.Sqrt(disc2);
                roots[0] = (-c - sd) / (2.0 * b);
                roots[1] = (-c + sd) / (2.0 * b);
                return 2;
            }

            // Depressed cubic: t = y - b/(3a) => y^3 + p*y + q = 0
            double invA = 1.0 / a;
            double bn = b * invA;
            double cn = c * invA;
            double dn = d * invA;

            double p = cn - bn * bn / 3.0;
            double q = (2.0 * bn * bn * bn) / 27.0 - (bn * cn) / 3.0 + dn;
            double shift = bn / 3.0;
            double disc = (q * q) / 4.0 + (p * p * p) / 27.0;

            if (disc > 1e-12)
            {
                double sd = Math.Sqrt(disc);
                double u = Math.Cbrt(-q * 0.5 + sd);
                double v = Math.Cbrt(-q * 0.5 - sd);
                roots[0] = u + v - shift;
                return 1;
            }
            if (Math.Abs(disc) <= 1e-12)
            {
                double u = Math.Cbrt(-q * 0.5);
                roots[0] = 2.0 * u - shift;
                roots[1] = -u - shift;
                return 2;
            }

            double r = Math.Sqrt(-(p * p * p) / 27.0);
            double cosArg = Math.Clamp(-q / (2.0 * r), -1.0, 1.0);
            double phi = Math.Acos(cosArg);
            double m = 2.0 * Math.Cbrt(r);
            roots[0] = m * Math.Cos(phi / 3.0) - shift;
            roots[1] = m * Math.Cos((phi + 2.0 * Math.PI) / 3.0) - shift;
            roots[2] = m * Math.Cos((phi + 4.0 * Math.PI) / 3.0) - shift;
            return 3;
        }

        public static IEnumerable<SceneNode> SceneNodes(SceneNode root)
        {
            if (root == null)
                yield break;

            var stack = new Stack<SceneNode>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                SceneNode current = stack.Pop();
                yield return current;
                if (current.Children != null)
                {
                    for (int i = current.Children.Count - 1; i >= 0; i--)
                    {
                        if (current.Children[i] != null)
                            stack.Push(current.Children[i]);
                    }
                }
            }
        }

        public static IEnumerable<SceneNodeWorldTransform> WorldTransformedSceneNodes(
            SceneNode root,
            Dictionary<SceneNode, float> nodeOpacities)
        {
            if (root == null)
                yield break;

            var stack = new Stack<SceneNodeWorldTransform>();
            float rootOp = (nodeOpacities != null && nodeOpacities.TryGetValue(root, out float ro)) ? ro : 1.0f;
            stack.Push(new SceneNodeWorldTransform
            {
                Node = root,
                Parent = null,
                WorldTransform = root.Transform,
                WorldOpacity = rootOp
            });

            while (stack.Count > 0)
            {
                SceneNodeWorldTransform cur = stack.Pop();
                yield return cur;

                if (cur.Node.Children != null)
                {
                    for (int i = cur.Node.Children.Count - 1; i >= 0; i--)
                    {
                        SceneNode child = cur.Node.Children[i];
                        if (child == null)
                            continue;
                        float childOp = (nodeOpacities != null && nodeOpacities.TryGetValue(child, out float co)) ? co : 1.0f;
                        stack.Push(new SceneNodeWorldTransform
                        {
                            Node = child,
                            Parent = cur.Node,
                            WorldTransform = cur.WorldTransform * child.Transform,
                            WorldOpacity = cur.WorldOpacity * childOp
                        });
                    }
                }
            }
        }

        public static Rect SceneNodeBounds(SceneNode root)
        {
            return ComputeSceneNodeBounds(root, exact: true);
        }

        public static Rect ApproximateSceneNodeBounds(SceneNode root)
        {
            return ComputeSceneNodeBounds(root, exact: false);
        }

        private static Rect ComputeSceneNodeBounds(SceneNode root, bool exact)
        {
            if (root == null)
                return Rect.zero;

            float minX = float.PositiveInfinity;
            float minY = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float maxY = float.NegativeInfinity;
            bool any = false;

            foreach (var entry in WorldTransformedSceneNodes(root, null))
            {
                SceneNode node = entry.Node;
                if (node.Shapes == null)
                    continue;

                Matrix2D xform = entry.WorldTransform;
                for (int s = 0; s < node.Shapes.Count; s++)
                {
                    Shape shape = node.Shapes[s];
                    if (shape == null || shape.Contours == null)
                        continue;

                    float strokePad = 0f;
                    if (shape.PathProps.Stroke != null && shape.PathProps.Stroke.HalfThickness > 0f)
                    {
                        float sx = new Vector2(xform.m00, xform.m10).magnitude;
                        float sy = new Vector2(xform.m01, xform.m11).magnitude;
                        strokePad = shape.PathProps.Stroke.HalfThickness * Mathf.Max(sx, sy);
                    }

                    for (int c = 0; c < shape.Contours.Length; c++)
                    {
                        BezierContour contour = shape.Contours[c];
                        if (contour.Segments == null || contour.Segments.Length == 0)
                            continue;

                        int segCount = SegmentCountInPath(contour.Segments, contour.Closed);
                        if (segCount == 0)
                        {
                            Vector2 pt = xform.MultiplyPoint(contour.Segments[0].P0);
                            ExpandRect(ref minX, ref minY, ref maxX, ref maxY, pt.x - strokePad, pt.y - strokePad, pt.x + strokePad, pt.y + strokePad);
                            any = true;
                            continue;
                        }

                        for (int i = 0; i < segCount; i++)
                        {
                            BezierSegment seg = TransformSegment(PathSegmentAtIndex(contour.Segments, i), xform);
                            if (exact)
                            {
                                Bounds(seg, out var bMin, out var bMax);
                                ExpandRect(ref minX, ref minY, ref maxX, ref maxY,
                                    bMin.x - strokePad, bMin.y - strokePad, bMax.x + strokePad, bMax.y + strokePad);
                            }
                            else
                            {
                                float sx0 = Mathf.Min(Mathf.Min(seg.P0.x, seg.P1.x), Mathf.Min(seg.P2.x, seg.P3.x));
                                float sy0 = Mathf.Min(Mathf.Min(seg.P0.y, seg.P1.y), Mathf.Min(seg.P2.y, seg.P3.y));
                                float sx1 = Mathf.Max(Mathf.Max(seg.P0.x, seg.P1.x), Mathf.Max(seg.P2.x, seg.P3.x));
                                float sy1 = Mathf.Max(Mathf.Max(seg.P0.y, seg.P1.y), Mathf.Max(seg.P2.y, seg.P3.y));
                                ExpandRect(ref minX, ref minY, ref maxX, ref maxY,
                                    sx0 - strokePad, sy0 - strokePad, sx1 + strokePad, sy1 + strokePad);
                            }
                            any = true;
                        }
                    }
                }
            }

            return any ? Rect.MinMaxRect(minX, minY, maxX, maxY) : Rect.zero;
        }

        private static void ExpandRect(
            ref float minX, ref float minY, ref float maxX, ref float maxY,
            float x0, float y0, float x1, float y1)
        {
            if (x0 < minX) minX = x0;
            if (y0 < minY) minY = y0;
            if (x1 > maxX) maxX = x1;
            if (y1 > maxY) maxY = y1;
        }

        public static void FlipVerticesInBounds(IList<Vector2> vertices, Rect bounds)
        {
            if (vertices == null)
                return;
            float ySum = bounds.yMin + bounds.yMax;
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector2 v = vertices[i];
                v.y = ySum - v.y;
                vertices[i] = v;
            }
        }

        public static void RealignVerticesInBounds(IList<Vector2> vertices, Rect bounds, bool flip)
        {
            if (vertices == null)
                return;
            float ox = bounds.xMin;
            float oy = bounds.yMin;
            float h = bounds.height;
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector2 v = vertices[i];
                float nx = v.x - ox;
                float ny = flip ? (h - (v.y - oy)) : (v.y - oy);
                vertices[i] = new Vector2(nx, ny);
            }
        }
    }
}
