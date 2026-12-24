// Clean-room Unbound VectorGraphics Curve Flattening & Stroke Tessellation (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.VectorGraphics
{
    public static partial class VectorUtils
    {
        public static void TessellateRect(Rect rect, out Vector2[] vertices, out ushort[] indices)
        {
            vertices = new[]
            {
                new Vector2(rect.xMin, rect.yMin),
                new Vector2(rect.xMax, rect.yMin),
                new Vector2(rect.xMax, rect.yMax),
                new Vector2(rect.xMin, rect.yMax)
            };
            indices = new ushort[] { 0, 1, 2, 0, 2, 3 };
        }

        public static void TessellateRectBorder(Rect rect, float halfThickness, out Vector2[] vertices, out ushort[] indices)
        {
            float ht = Mathf.Max(0f, halfThickness);
            float ox0 = rect.xMin - ht;
            float oy0 = rect.yMin - ht;
            float ox1 = rect.xMax + ht;
            float oy1 = rect.yMax + ht;

            float ix0 = Mathf.Min(rect.xMin + ht, rect.center.x);
            float iy0 = Mathf.Min(rect.yMin + ht, rect.center.y);
            float ix1 = Mathf.Max(rect.xMax - ht, rect.center.x);
            float iy1 = Mathf.Max(rect.yMax - ht, rect.center.y);

            vertices = new[]
            {
                new Vector2(ox0, oy0), // 0 outer TL
                new Vector2(ox1, oy0), // 1 outer TR
                new Vector2(ox1, oy1), // 2 outer BR
                new Vector2(ox0, oy1), // 3 outer BL
                new Vector2(ix0, iy0), // 4 inner TL
                new Vector2(ix1, iy0), // 5 inner TR
                new Vector2(ix1, iy1), // 6 inner BR
                new Vector2(ix0, iy1)  // 7 inner BL
            };

            indices = new ushort[]
            {
                0, 1, 5,  0, 5, 4, // top
                1, 2, 6,  1, 6, 5, // right
                2, 3, 7,  2, 7, 6, // bottom
                3, 0, 4,  3, 4, 7  // left
            };
        }

        public static void TessellatePath(
            BezierContour contour,
            PathProperties pathProps,
            TessellationOptions tessellateOptions,
            out Vector2[] vertices,
            out ushort[] indices)
        {
            vertices = Array.Empty<Vector2>();
            indices = Array.Empty<ushort>();

            if (contour.Segments == null || contour.Segments.Length == 0 ||
                (!contour.Closed && contour.Segments.Length < 2) ||
                pathProps.Stroke == null || pathProps.Stroke.HalfThickness <= 0f)
            {
                return;
            }

            var flatPoints = new List<Vector2>(32);
            FlattenContour(contour, Matrix2D.identity, tessellateOptions, flatPoints);
            if (flatPoints.Count < 2)
                return;

            var chunks = new List<VectorClip.MeshChunk>(1);
            var outVerts = new List<Vector2>(flatPoints.Count * 4);
            var outIdx = new List<ushort>(flatPoints.Count * 6);
            ExpandPolylineStrokeChunked(flatPoints, contour.Closed, pathProps, tessellateOptions, outVerts, outIdx, chunks);
            if (outVerts.Count > 0 && outIdx.Count > 0)
            {
                chunks.Add(new VectorClip.MeshChunk { Vertices = outVerts.ToArray(), Indices = outIdx.ToArray() });
            }

            if (chunks.Count > 0)
            {
                vertices = chunks[0].Vertices;
                indices = chunks[0].Indices;
            }
        }

        internal static void FlattenContour(
            BezierContour contour,
            Matrix2D transform,
            TessellationOptions options,
            List<Vector2> outPoints)
        {
            outPoints.Clear();
            if (contour.Segments == null || contour.Segments.Length == 0)
                return;

            int segCount = SegmentCountInPath(contour.Segments, contour.Closed);
            if (segCount == 0)
            {
                outPoints.Add(transform.MultiplyPoint(contour.Segments[0].P0));
                return;
            }

            float stepDist = options.StepDistance > 0f ? options.StepDistance : float.MaxValue;
            float maxCord = options.MaxCordDeviation > 0f ? options.MaxCordDeviation : float.MaxValue;
            float maxTan = options.MaxTanAngleDeviation > 0f ? options.MaxTanAngleDeviation : float.MaxValue;
            float maxCos = maxTan < Mathf.PI ? Mathf.Cos(maxTan) : -2f;

            Vector2 first = transform.MultiplyPoint(contour.Segments[0].P0);
            outPoints.Add(first);

            for (int i = 0; i < segCount; i++)
            {
                BezierSegment seg = TransformSegment(PathSegmentAtIndex(contour.Segments, i), transform);
                FlattenCubicRecursive(seg, stepDist, maxCord, maxCos, outPoints, 0);
            }

            // For closed contours remove duplicate closing vertex if it coincides with the start
            if (contour.Closed && outPoints.Count > 2)
            {
                if ((outPoints[0] - outPoints[outPoints.Count - 1]).sqrMagnitude <= Epsilon)
                    outPoints.RemoveAt(outPoints.Count - 1);
            }
        }

        private static void FlattenCubicRecursive(
            BezierSegment s,
            float stepDist,
            float maxCord,
            float maxCos,
            List<Vector2> outPoints,
            int depth)
        {
            Vector2 d = s.P3 - s.P0;
            float chordSq = d.sqrMagnitude;
            float chord = Mathf.Sqrt(chordSq);

            if (depth >= 10)
            {
                AppendPointUnique(outPoints, s.P3);
                return;
            }

            if (chord <= 1e-5f)
            {
                // Handle closed loops / teardrops where P0 == P3 but control points diverge
                float ctrlSpanSq = Mathf.Max((s.P1 - s.P0).sqrMagnitude, (s.P2 - s.P0).sqrMagnitude);
                if (ctrlSpanSq <= 1e-10f)
                {
                    AppendPointUnique(outPoints, s.P3);
                    return;
                }
                SplitSegment(s, 0.5f, out var loopL, out var loopR);
                FlattenCubicRecursive(loopL, stepDist, maxCord, maxCos, outPoints, depth + 1);
                FlattenCubicRecursive(loopR, stepDist, maxCord, maxCos, outPoints, depth + 1);
                return;
            }

            // Straight line fast-path: zero curvature needs no subdivision
            float invChord = 1f / chord;
            float cross1 = Mathf.Abs((s.P1.x - s.P0.x) * d.y - (s.P1.y - s.P0.y) * d.x) * invChord;
            float cross2 = Mathf.Abs((s.P2.x - s.P0.x) * d.y - (s.P2.y - s.P0.y) * d.x) * invChord;
            float maxCtrlDist = Mathf.Max(cross1, cross2);
            if (maxCtrlDist <= 1e-5f)
            {
                float dot1 = (s.P1.x - s.P0.x) * d.x + (s.P1.y - s.P0.y) * d.y;
                float dot2 = (s.P2.x - s.P0.x) * d.x + (s.P2.y - s.P0.y) * d.y;
                if (dot1 >= -1e-5f && dot1 <= chordSq + 1e-5f && dot2 >= -1e-5f && dot2 <= chordSq + 1e-5f)
                {
                    AppendPointUnique(outPoints, s.P3);
                    return;
                }
            }

            bool needSplit = false;

            // 1. StepDistance check (only for curved segments)
            if (stepDist < float.MaxValue && chord > stepDist)
            {
                needSplit = true;
            }

            // 2. Chord deviation check (control points perpendicular distance to chord)
            if (!needSplit && maxCord < float.MaxValue)
            {
                // Cubic Bezier curve lies inside convex hull of control points; max distance <= 0.75 * max(cross1, cross2)
                if (0.75f * maxCtrlDist > maxCord)
                {
                    needSplit = true;
                }
            }

            // 3. Tangent angle deviation check
            if (!needSplit && maxCos > -1.5f)
            {
                Vector2 t0 = EvalTangent(s, 0f);
                Vector2 tMid = EvalTangent(s, 0.5f);
                Vector2 t1 = EvalTangent(s, 1f);
                if (Vector2.Dot(t0, tMid) < maxCos || Vector2.Dot(tMid, t1) < maxCos || Vector2.Dot(t0, t1) < maxCos)
                {
                    needSplit = true;
                }
            }

            if (needSplit)
            {
                SplitSegment(s, 0.5f, out var left, out var right);
                FlattenCubicRecursive(left, stepDist, maxCord, maxCos, outPoints, depth + 1);
                FlattenCubicRecursive(right, stepDist, maxCord, maxCos, outPoints, depth + 1);
            }
            else
            {
                AppendPointUnique(outPoints, s.P3);
            }
        }

        private static void AppendPointUnique(List<Vector2> pts, Vector2 p)
        {
            if (pts.Count == 0 || (pts[pts.Count - 1] - p).sqrMagnitude > 1e-8f)
                pts.Add(p);
        }

        internal static void ExpandPolylineStrokeChunked(
            List<Vector2> points,
            bool closed,
            PathProperties pathProps,
            TessellationOptions options,
            List<Vector2> outVerts,
            List<ushort> outIndices,
            List<VectorClip.MeshChunk> outChunks)
        {
            if (points == null || points.Count < 2 || pathProps.Stroke == null || pathProps.Stroke.HalfThickness <= 0f)
                return;

            float[] rawPattern = pathProps.Stroke.Pattern;
            if (TryNormalizeDashPattern(rawPattern, out float[] pattern, out double totalPatLen))
            {
                float safeOffset = pathProps.Stroke.PatternOffset;
                if (float.IsNaN(safeOffset) || float.IsInfinity(safeOffset))
                    safeOffset = 0f;

                if (BuildDashedPolylines(points, closed, pattern, totalPatLen, safeOffset, out List<List<Vector2>> dashes))
                {
                    for (int d = 0; d < dashes.Count; d++)
                    {
                        ExpandSingleStroke(dashes[d], closed: false, pathProps, options, outVerts, outIndices, outChunks);
                    }
                    return;
                }
            }

            // Solid stroke (or valid fallback preserving `closed`)
            ExpandSingleStroke(points, closed, pathProps, options, outVerts, outIndices, outChunks);
        }

        private static bool TryNormalizeDashPattern(float[] rawPattern, out float[] pattern, out double totalPatLen)
        {
            pattern = null;
            totalPatLen = 0.0;
            if (rawPattern == null || rawPattern.Length == 0)
                return false;

            for (int i = 0; i < rawPattern.Length; i++)
            {
                float v = rawPattern[i];
                if (v < 0f || float.IsNaN(v) || float.IsInfinity(v))
                    return false;
            }

            // SVG 1.1: if dash array has odd length, duplicate it to form even on/off pairs
            if ((rawPattern.Length & 1) == 1)
            {
                pattern = new float[rawPattern.Length * 2];
                Array.Copy(rawPattern, 0, pattern, 0, rawPattern.Length);
                Array.Copy(rawPattern, 0, pattern, rawPattern.Length, rawPattern.Length);
            }
            else
            {
                pattern = rawPattern;
            }

            for (int i = 0; i < pattern.Length; i++)
                totalPatLen += pattern[i];

            return totalPatLen > Epsilon;
        }

        private static bool BuildDashedPolylines(
            List<Vector2> pts,
            bool closed,
            float[] pattern,
            double totalPatLen,
            float offset,
            out List<List<Vector2>> result)
        {
            result = new List<List<Vector2>>();

            int segCount = closed ? pts.Count : pts.Count - 1;
            double maxSegLen = 0.0;
            for (int i = 0; i < segCount; i++)
            {
                double len = Vector2.Distance(pts[i], pts[(i + 1) % pts.Count]);
                if (len > maxSegLen) maxSegLen = len;
            }

            // Guard against sub-precision microscopic dash patterns that would stall or explode geometry
            if (maxSegLen > 0.0 && totalPatLen <= maxSegLen * 1e-4)
                return false;

            double wrappedOffset = offset % totalPatLen;
            if (wrappedOffset < 0.0) wrappedOffset += totalPatLen;

            int patIdx = 0;
            double patRem = pattern[0];
            int guard = 0;
            while (wrappedOffset > patRem && guard < pattern.Length)
            {
                wrappedOffset -= patRem;
                patIdx = (patIdx + 1) % pattern.Length;
                patRem = pattern[patIdx];
                guard++;
            }
            patRem = Math.Max(0.0, patRem - wrappedOffset);
            bool drawing = (patIdx & 1) == 0;

            List<Vector2> currentDash = drawing ? new List<Vector2>(8) : null;

            for (int i = 0; i < segCount; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % pts.Count];
                double segLen = Vector2.Distance(a, b);
                if (segLen <= Epsilon)
                    continue;

                double consumed = 0.0;
                while (consumed < segLen - 1e-7)
                {
                    if (patRem <= 1e-9)
                    {
                        int zeroGuard = 0;
                        while (patRem <= 1e-9 && zeroGuard < pattern.Length)
                        {
                            if (drawing && currentDash != null)
                            {
                                if (currentDash.Count >= 2)
                                    result.Add(currentDash);
                                currentDash = null;
                            }
                            patIdx = (patIdx + 1) % pattern.Length;
                            patRem = pattern[patIdx];
                            drawing = (patIdx & 1) == 0;
                            zeroGuard++;
                        }
                        if (patRem <= 1e-9)
                            break;
                    }

                    double step = Math.Min(segLen - consumed, patRem);
                    double nextConsumed = consumed + step;
                    if (nextConsumed <= consumed)
                        break;

                    if (drawing)
                    {
                        float t0 = (float)(consumed / segLen);
                        float t1 = (float)(nextConsumed / segLen);
                        Vector2 pStart = Vector2.Lerp(a, b, t0);
                        Vector2 pEnd = Vector2.Lerp(a, b, t1);
                        if (currentDash == null)
                            currentDash = new List<Vector2>(8);
                        AppendPointUnique(currentDash, pStart);
                        AppendPointUnique(currentDash, pEnd);
                    }

                    consumed = nextConsumed;
                    patRem -= step;

                    if (patRem <= 1e-9)
                    {
                        if (drawing && currentDash != null)
                        {
                            if (currentDash.Count >= 2)
                                result.Add(currentDash);
                            currentDash = null;
                        }
                        patIdx = (patIdx + 1) % pattern.Length;
                        patRem = pattern[patIdx];
                        drawing = (patIdx & 1) == 0;
                    }
                }
            }

            if (drawing && currentDash != null && currentDash.Count >= 2)
                result.Add(currentDash);

            return true;
        }

        private static void FlushStrokeChunkIfNeeded(
            List<Vector2> outVerts,
            List<ushort> outIndices,
            List<VectorClip.MeshChunk> outChunks,
            int neededVerts)
        {
            if (outVerts.Count + neededVerts > 60000 && outVerts.Count > 0 && outIndices.Count > 0)
            {
                outChunks.Add(new VectorClip.MeshChunk
                {
                    Vertices = outVerts.ToArray(),
                    Indices = outIndices.ToArray()
                });
                outVerts.Clear();
                outIndices.Clear();
            }
        }

        private static void ExpandSingleStroke(
            List<Vector2> pts,
            bool closed,
            PathProperties props,
            TessellationOptions options,
            List<Vector2> outVerts,
            List<ushort> outIndices,
            List<VectorClip.MeshChunk> outChunks)
        {
            int n = pts.Count;
            if (n < 2)
                return;

            float ht = props.Stroke.HalfThickness;
            float miterLimit = props.Stroke.TippedCornerLimit > 0f ? props.Stroke.TippedCornerLimit : 4f;
            int roundSteps = ComputeRoundArcSteps(ht, options);

            int segCount = closed ? n : n - 1;
            var dirs = new Vector2[segCount];
            var norms = new Vector2[segCount];
            var validSeg = new bool[segCount];

            for (int i = 0; i < segCount; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % n];
                Vector2 d = b - a;
                float len = d.magnitude;
                if (len > Epsilon)
                {
                    d /= len;
                    dirs[i] = d;
                    norms[i] = new Vector2(-d.y, d.x);
                    validSeg[i] = true;
                }
            }

            // Emit segment body quads
            for (int i = 0; i < segCount; i++)
            {
                if (!validSeg[i])
                    continue;
                FlushStrokeChunkIfNeeded(outVerts, outIndices, outChunks, 4);
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % n];
                Vector2 nOff = norms[i] * ht;

                ushort i0 = PushVert(outVerts, a + nOff);
                ushort i1 = PushVert(outVerts, a - nOff);
                ushort i2 = PushVert(outVerts, b - nOff);
                ushort i3 = PushVert(outVerts, b + nOff);
                PushTri(outIndices, i0, i1, i2);
                PushTri(outIndices, i0, i2, i3);
            }

            // Emit joins
            int joinCount = closed ? segCount : segCount - 1;
            for (int j = 0; j < joinCount; j++)
            {
                int prevSeg = j;
                int nextSeg = (j + 1) % segCount;
                if (!validSeg[prevSeg] || !validSeg[nextSeg])
                    continue;
                FlushStrokeChunkIfNeeded(outVerts, outIndices, outChunks, roundSteps + 4);

                Vector2 corner = pts[(j + 1) % n];
                Vector2 d0 = dirs[prevSeg];
                Vector2 d1 = dirs[nextSeg];
                float cross = d0.x * d1.y - d0.y * d1.x;
                if (Mathf.Abs(cross) <= 1e-4f)
                    continue;

                // Determine outer normal side (convex outside of turn)
                float side = cross > 0f ? -1f : 1f;
                Vector2 n0 = norms[prevSeg] * (side * ht);
                Vector2 n1 = norms[nextSeg] * (side * ht);

                EmitJoin(corner, n0, n1, d0, d1, ht, miterLimit, props.Corners, roundSteps, outVerts, outIndices);
            }

            // Emit open caps
            if (!closed)
            {
                int firstValid = -1;
                int lastValid = -1;
                for (int i = 0; i < segCount; i++)
                {
                    if (validSeg[i])
                    {
                        if (firstValid < 0) firstValid = i;
                        lastValid = i;
                    }
                }
                if (firstValid >= 0)
                {
                    FlushStrokeChunkIfNeeded(outVerts, outIndices, outChunks, (roundSteps + 4) * 2);
                    EmitCap(pts[firstValid], -dirs[firstValid], norms[firstValid], ht, props.Head, roundSteps, outVerts, outIndices);
                    EmitCap(pts[lastValid + 1], dirs[lastValid], norms[lastValid], ht, props.Tail, roundSteps, outVerts, outIndices);
                }
            }
        }

        private static void EmitJoin(
            Vector2 center,
            Vector2 n0,
            Vector2 n1,
            Vector2 d0,
            Vector2 d1,
            float ht,
            float miterLimit,
            PathCorner cornerStyle,
            int roundSteps,
            List<Vector2> outVerts,
            List<ushort> outIndices)
        {
            Vector2 p0 = center + n0;
            Vector2 p1 = center + n1;

            if (cornerStyle == PathCorner.Round)
            {
                EmitArcFan(center, n0, n1, ht, roundSteps, outVerts, outIndices);
                return;
            }

            if (cornerStyle == PathCorner.Tipped)
            {
                Vector2 miterPt = IntersectLines(p0, p0 + d0, p1, p1 + d1);
                if (float.IsFinite(miterPt.x) && float.IsFinite(miterPt.y))
                {
                    float miterLen = Vector2.Distance(center, miterPt);
                    if (miterLen <= miterLimit * ht)
                    {
                        ushort ic = PushVert(outVerts, center);
                        ushort i0 = PushVert(outVerts, p0);
                        ushort im = PushVert(outVerts, miterPt);
                        ushort i1 = PushVert(outVerts, p1);
                        PushTri(outIndices, ic, i0, im);
                        PushTri(outIndices, ic, im, i1);
                        return;
                    }
                }
            }

            // Beveled (or miter fallback)
            ushort bc = PushVert(outVerts, center);
            ushort b0 = PushVert(outVerts, p0);
            ushort b1 = PushVert(outVerts, p1);
            PushTri(outIndices, bc, b0, b1);
        }

        private static void EmitCap(
            Vector2 tip,
            Vector2 outwardDir,
            Vector2 normal,
            float ht,
            PathEnding ending,
            int roundSteps,
            List<Vector2> outVerts,
            List<ushort> outIndices)
        {
            if (ending == PathEnding.Chop)
                return;

            Vector2 nOff = normal * ht;
            if (ending == PathEnding.Square)
            {
                Vector2 ext = outwardDir * ht;
                ushort i0 = PushVert(outVerts, tip + nOff);
                ushort i1 = PushVert(outVerts, tip - nOff);
                ushort i2 = PushVert(outVerts, tip - nOff + ext);
                ushort i3 = PushVert(outVerts, tip + nOff + ext);
                PushTri(outIndices, i0, i1, i2);
                PushTri(outIndices, i0, i2, i3);
                return;
            }

            // Round cap: semicircle fan from +normal around outwardDir to -normal
            float startAng = Mathf.Atan2(normal.y, normal.x);
            float outAng = Mathf.Atan2(outwardDir.y, outwardDir.x);
            float delta = Mathf.DeltaAngle(startAng * Mathf.Rad2Deg, outAng * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            float sweep = delta >= 0f ? Mathf.PI : -Mathf.PI;
            int steps = Mathf.Max(4, roundSteps);

            ushort ic = PushVert(outVerts, tip);
            ushort prev = PushVert(outVerts, tip + nOff);
            for (int s = 1; s <= steps; s++)
            {
                float ang = startAng + sweep * ((float)s / steps);
                Vector2 pt = new Vector2(tip.x + Mathf.Cos(ang) * ht, tip.y + Mathf.Sin(ang) * ht);
                ushort cur = PushVert(outVerts, pt);
                PushTri(outIndices, ic, prev, cur);
                prev = cur;
            }
        }

        private static void EmitArcFan(
            Vector2 center,
            Vector2 v0,
            Vector2 v1,
            float radius,
            int maxSteps,
            List<Vector2> outVerts,
            List<ushort> outIndices)
        {
            float a0 = Mathf.Atan2(v0.y, v0.x);
            float a1 = Mathf.Atan2(v1.y, v1.x);
            float delta = Mathf.DeltaAngle(a0 * Mathf.Rad2Deg, a1 * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            int steps = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(delta) / (Mathf.PI / Mathf.Max(4, maxSteps))));

            ushort ic = PushVert(outVerts, center);
            ushort prev = PushVert(outVerts, center + v0);
            for (int s = 1; s <= steps; s++)
            {
                float ang = a0 + delta * ((float)s / steps);
                Vector2 pt = new Vector2(center.x + Mathf.Cos(ang) * radius, center.y + Mathf.Sin(ang) * radius);
                ushort cur = PushVert(outVerts, pt);
                PushTri(outIndices, ic, prev, cur);
                prev = cur;
            }
        }

        private static int ComputeRoundArcSteps(float radius, TessellationOptions options)
        {
            int steps = 6;
            if (options.MaxCordDeviation > 1e-4f && options.MaxCordDeviation < radius)
            {
                float cosHalf = Mathf.Clamp(1f - options.MaxCordDeviation / radius, -1f, 1f);
                float angle = 2f * Mathf.Acos(cosHalf);
                if (angle > 0.01f)
                    steps = Mathf.Max(steps, Mathf.CeilToInt(Mathf.PI / angle));
            }
            else if (options.MaxTanAngleDeviation > 0.01f && options.MaxTanAngleDeviation < Mathf.PI && radius > 4f)
            {
                steps = Mathf.Max(steps, Mathf.CeilToInt(Mathf.PI / options.MaxTanAngleDeviation));
            }
            return Mathf.Clamp(steps, 4, 16);
        }

        private static ushort PushVert(List<Vector2> verts, Vector2 p)
        {
            ushort idx = (ushort)verts.Count;
            verts.Add(p);
            return idx;
        }

        private static void PushTri(List<ushort> indices, ushort a, ushort b, ushort c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }
    }
}
