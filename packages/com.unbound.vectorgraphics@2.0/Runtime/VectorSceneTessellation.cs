// Clean-room Unbound VectorGraphics Scene Graph Tessellation (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.VectorGraphics
{
    public static partial class VectorUtils
    {
        public static List<Geometry> TessellateScene(
            Scene scene,
            TessellationOptions tessellationOptions,
            Dictionary<SceneNode, float> nodeOpacities = null)
        {
            var result = new List<Geometry>();
            if (scene == null || scene.Root == null)
                return result;

            var clipStack = new List<VectorClip.ClipLayer>(4);
            TessellateNodeRecursive(scene.Root, Matrix2D.identity, 1f, tessellationOptions, nodeOpacities, clipStack, result);
            return result;
        }

        private static void TessellateNodeRecursive(
            SceneNode node,
            Matrix2D parentWorld,
            float parentOpacity,
            TessellationOptions options,
            Dictionary<SceneNode, float> nodeOpacities,
            List<VectorClip.ClipLayer> clipStack,
            List<Geometry> output)
        {
            if (node == null)
                return;

            Matrix2D worldTransform = parentWorld * node.Transform;
            float nodeOp = (nodeOpacities != null && nodeOpacities.TryGetValue(node, out float op)) ? op : 1f;
            float worldOpacity = parentOpacity * nodeOp;

            int pushedClips = 0;
            if (node.Clipper != null)
            {
                var clipContours = new List<List<Vector2>>(4);
                FillMode clipMode = FillMode.NonZero;
                CollectClipperContours(node.Clipper, worldTransform, options, clipContours, ref clipMode);
                clipStack.Add(new VectorClip.ClipLayer { Contours = clipContours, FillMode = clipMode });
                pushedClips = 1;
            }

            if (node.Shapes != null)
            {
                for (int i = 0; i < node.Shapes.Count; i++)
                {
                    Shape shape = node.Shapes[i];
                    if (shape == null || shape.Contours == null || shape.Contours.Length == 0)
                        continue;

                    TessellateShape(shape, worldTransform, worldOpacity, options, clipStack, output);
                }
            }

            if (node.Children != null)
            {
                for (int i = 0; i < node.Children.Count; i++)
                {
                    TessellateNodeRecursive(node.Children[i], worldTransform, worldOpacity, options, nodeOpacities, clipStack, output);
                }
            }

            if (pushedClips > 0)
            {
                clipStack.RemoveAt(clipStack.Count - 1);
            }
        }

        private static void CollectClipperContours(
            SceneNode clipperNode,
            Matrix2D parentWorld,
            TessellationOptions options,
            List<List<Vector2>> outContours,
            ref FillMode clipFillMode)
        {
            if (clipperNode == null)
                return;

            Matrix2D xform = parentWorld * clipperNode.Transform;
            if (clipperNode.Shapes != null)
            {
                for (int i = 0; i < clipperNode.Shapes.Count; i++)
                {
                    Shape s = clipperNode.Shapes[i];
                    if (s == null || s.Contours == null)
                        continue;
                    if (s.Fill != null)
                        clipFillMode = s.Fill.Mode;

                    for (int c = 0; c < s.Contours.Length; c++)
                    {
                        var pts = new List<Vector2>(16);
                        FlattenContour(s.Contours[c], xform, options, pts);
                        if (pts.Count >= 3)
                            outContours.Add(pts);
                    }
                }
            }

            if (clipperNode.Children != null)
            {
                for (int i = 0; i < clipperNode.Children.Count; i++)
                {
                    CollectClipperContours(clipperNode.Children[i], xform, options, outContours, ref clipFillMode);
                }
            }
        }

        private static void TessellateShape(
            Shape shape,
            Matrix2D worldTransform,
            float worldOpacity,
            TessellationOptions options,
            List<VectorClip.ClipLayer> clipStack,
            List<Geometry> output)
        {
            bool hasClip = clipStack.Count > 0;
            bool hasFill = shape.Fill != null;
            bool hasStroke = shape.PathProps.Stroke != null && shape.PathProps.Stroke.HalfThickness > 0f;
            if (!hasFill && !hasStroke)
                return;

            // Compute unclipped local bounds for gradient/texture UV mapping
            var localContours = new List<List<Vector2>>(shape.Contours.Length);
            float minX = float.PositiveInfinity, minY = float.PositiveInfinity;
            float maxX = float.NegativeInfinity, maxY = float.NegativeInfinity;
            bool anyPt = false;

            for (int c = 0; c < shape.Contours.Length; c++)
            {
                var pts = new List<Vector2>(16);
                FlattenContour(shape.Contours[c], Matrix2D.identity, options, pts);
                localContours.Add(pts);
                for (int p = 0; p < pts.Count; p++)
                {
                    Vector2 v = pts[p];
                    if (v.x < minX) minX = v.x;
                    if (v.y < minY) minY = v.y;
                    if (v.x > maxX) maxX = v.x;
                    if (v.y > maxY) maxY = v.y;
                    anyPt = true;
                }
            }

            if (!anyPt)
                return;

            Rect unclippedLocalBounds = Rect.MinMaxRect(minX, minY, maxX, maxY);

            // Fast bounding-box clip check when all clip layers are axis-aligned rectangles
            bool fillNeedsClip = hasClip;
            bool strokeNeedsClip = hasClip;
            if (hasClip && TryGetCombinedClipRect(clipStack, out Rect combinedClipRect))
            {
                Rect worldBounds = TransformRectBounds(unclippedLocalBounds, worldTransform);
                float strokeWorldPad = 0f;
                if (hasStroke)
                {
                    float sx = new Vector2(worldTransform.m00, worldTransform.m10).magnitude;
                    float sy = new Vector2(worldTransform.m01, worldTransform.m11).magnitude;
                    float miter = shape.PathProps.Stroke.TippedCornerLimit > 0f ? shape.PathProps.Stroke.TippedCornerLimit : 4f;
                    strokeWorldPad = shape.PathProps.Stroke.HalfThickness * Mathf.Max(sx, sy) * Mathf.Max(1f, miter);
                }

                // Trivial reject if completely outside clip rect
                if (worldBounds.xMax + strokeWorldPad < combinedClipRect.xMin ||
                    worldBounds.xMin - strokeWorldPad > combinedClipRect.xMax ||
                    worldBounds.yMax + strokeWorldPad < combinedClipRect.yMin ||
                    worldBounds.yMin - strokeWorldPad > combinedClipRect.yMax)
                {
                    return;
                }

                // Trivial accept if completely inside clip rect
                if (worldBounds.xMin >= combinedClipRect.xMin &&
                    worldBounds.xMax <= combinedClipRect.xMax &&
                    worldBounds.yMin >= combinedClipRect.yMin &&
                    worldBounds.yMax <= combinedClipRect.yMax)
                {
                    fillNeedsClip = false;
                }

                if (worldBounds.xMin - strokeWorldPad >= combinedClipRect.xMin &&
                    worldBounds.xMax + strokeWorldPad <= combinedClipRect.xMax &&
                    worldBounds.yMin - strokeWorldPad >= combinedClipRect.yMin &&
                    worldBounds.yMax + strokeWorldPad <= combinedClipRect.yMax)
                {
                    strokeNeedsClip = false;
                }
            }

            // 1. Fill geometry
            if (hasFill)
            {
                var fillChunks = new List<VectorClip.MeshChunk>(1);
                if (!fillNeedsClip)
                {
                    VectorClip.TriangulateAndClipChunked(
                        localContours,
                        shape.Fill.Mode,
                        null,
                        shape.IsConvex,
                        fillChunks);

                    for (int ch = 0; ch < fillChunks.Count; ch++)
                    {
                        output.Add(BuildGeometryEntry(
                            fillChunks[ch].Vertices, fillChunks[ch].Indices, shape.Fill, shape.FillTransform,
                            worldTransform, worldOpacity, unclippedLocalBounds));
                    }
                }
                else
                {
                    var worldContours = TransformContours(localContours, worldTransform);
                    VectorClip.TriangulateAndClipChunked(
                        worldContours,
                        shape.Fill.Mode,
                        clipStack,
                        isConvexHint: false,
                        fillChunks);

                    Matrix2D invWorld = worldTransform.Inverse();
                    bool invertible = invWorld != Matrix2D.zero;
                    for (int ch = 0; ch < fillChunks.Count; ch++)
                    {
                        Vector2[] worldVerts = fillChunks[ch].Vertices;
                        ushort[] idx = fillChunks[ch].Indices;
                        if (invertible)
                        {
                            for (int v = 0; v < worldVerts.Length; v++)
                                worldVerts[v] = invWorld.MultiplyPoint(worldVerts[v]);

                            output.Add(BuildGeometryEntry(
                                worldVerts, idx, shape.Fill, shape.FillTransform,
                                worldTransform, worldOpacity, unclippedLocalBounds));
                        }
                        else
                        {
                            Rect worldBounds = Bounds(worldVerts);
                            output.Add(BuildGeometryEntry(
                                worldVerts, idx, shape.Fill, shape.FillTransform,
                                Matrix2D.identity, worldOpacity, worldBounds));
                        }
                    }
                }
            }

            // 2. Stroke geometry
            if (hasStroke)
            {
                var strokeVerts = new List<Vector2>(64);
                var strokeIndices = new List<ushort>(96);
                var strokeChunks = new List<VectorClip.MeshChunk>(1);

                for (int c = 0; c < shape.Contours.Length; c++)
                {
                    ExpandPolylineStrokeChunked(localContours[c], shape.Contours[c].Closed, shape.PathProps, options, strokeVerts, strokeIndices, strokeChunks);
                }
                if (strokeVerts.Count > 0 && strokeIndices.Count > 0)
                {
                    strokeChunks.Add(new VectorClip.MeshChunk
                    {
                        Vertices = strokeVerts.ToArray(),
                        Indices = strokeIndices.ToArray()
                    });
                }

                if (strokeChunks.Count > 0)
                {
                    IFill strokeFill = shape.PathProps.Stroke.Fill ?? new SolidFill { Color = Color.black };
                    Matrix2D strokeFillTransform = shape.PathProps.Stroke.FillTransform;

                    if (!strokeNeedsClip)
                    {
                        for (int ch = 0; ch < strokeChunks.Count; ch++)
                        {
                            output.Add(BuildGeometryEntry(
                                strokeChunks[ch].Vertices, strokeChunks[ch].Indices,
                                strokeFill, strokeFillTransform,
                                worldTransform, worldOpacity, unclippedLocalBounds));
                        }
                    }
                    else
                    {
                        var clippedChunks = new List<VectorClip.MeshChunk>(strokeChunks.Count);
                        for (int ch = 0; ch < strokeChunks.Count; ch++)
                        {
                            ClipStrokeTrianglesChunked(
                                strokeChunks[ch].Vertices, strokeChunks[ch].Indices,
                                worldTransform, clipStack, clippedChunks);
                        }

                        Matrix2D invWorld = worldTransform.Inverse();
                        bool invertible = invWorld != Matrix2D.zero;
                        for (int ch = 0; ch < clippedChunks.Count; ch++)
                        {
                            Vector2[] clippedVerts = clippedChunks[ch].Vertices;
                            ushort[] clippedIdx = clippedChunks[ch].Indices;
                            if (invertible)
                            {
                                for (int v = 0; v < clippedVerts.Length; v++)
                                    clippedVerts[v] = invWorld.MultiplyPoint(clippedVerts[v]);

                                output.Add(BuildGeometryEntry(
                                    clippedVerts, clippedIdx, strokeFill, strokeFillTransform,
                                    worldTransform, worldOpacity, unclippedLocalBounds));
                            }
                            else
                            {
                                output.Add(BuildGeometryEntry(
                                    clippedVerts, clippedIdx, strokeFill, strokeFillTransform,
                                    Matrix2D.identity, worldOpacity, Bounds(clippedVerts)));
                            }
                        }
                    }
                }
            }
        }

        private static List<List<Vector2>> TransformContours(List<List<Vector2>> localContours, Matrix2D xform)
        {
            var worldContours = new List<List<Vector2>>(localContours.Count);
            for (int c = 0; c < localContours.Count; c++)
            {
                var src = localContours[c];
                var dst = new List<Vector2>(src.Count);
                for (int i = 0; i < src.Count; i++)
                    dst.Add(xform.MultiplyPoint(src[i]));
                worldContours.Add(dst);
            }
            return worldContours;
        }

        private static void ClipStrokeTrianglesChunked(
            Vector2[] localVerts,
            ushort[] localIndices,
            Matrix2D worldTransform,
            List<VectorClip.ClipLayer> clipStack,
            List<VectorClip.MeshChunk> outChunks)
        {
            if (TryGetCombinedClipRect(clipStack, out Rect clipRect))
            {
                ClipTrianglesToRectChunked(localVerts, localIndices, worldTransform, clipRect, outChunks);
                return;
            }

            var triContours = new List<List<Vector2>>(localIndices.Length / 3);
            for (int i = 0; i < localIndices.Length; i += 3)
            {
                Vector2 a = worldTransform.MultiplyPoint(localVerts[localIndices[i]]);
                Vector2 b = worldTransform.MultiplyPoint(localVerts[localIndices[i + 1]]);
                Vector2 c = worldTransform.MultiplyPoint(localVerts[localIndices[i + 2]]);
                float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
                if (Mathf.Abs(area) <= Epsilon)
                    continue;
                if (area < 0f)
                    triContours.Add(new List<Vector2> { a, c, b });
                else
                    triContours.Add(new List<Vector2> { a, b, c });
            }

            VectorClip.TriangulateAndClipChunked(triContours, FillMode.NonZero, clipStack, isConvexHint: false, outChunks);
        }

        private static Rect TransformRectBounds(Rect local, Matrix2D m)
        {
            Vector2 c0 = m.MultiplyPoint(new Vector2(local.xMin, local.yMin));
            Vector2 c1 = m.MultiplyPoint(new Vector2(local.xMax, local.yMin));
            Vector2 c2 = m.MultiplyPoint(new Vector2(local.xMax, local.yMax));
            Vector2 c3 = m.MultiplyPoint(new Vector2(local.xMin, local.yMax));
            float minX = Mathf.Min(Mathf.Min(c0.x, c1.x), Mathf.Min(c2.x, c3.x));
            float maxX = Mathf.Max(Mathf.Max(c0.x, c1.x), Mathf.Max(c2.x, c3.x));
            float minY = Mathf.Min(Mathf.Min(c0.y, c1.y), Mathf.Min(c2.y, c3.y));
            float maxY = Mathf.Max(Mathf.Max(c0.y, c1.y), Mathf.Max(c2.y, c3.y));
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        private static bool TryGetCombinedClipRect(List<VectorClip.ClipLayer> clipStack, out Rect combined)
        {
            combined = new Rect(float.NegativeInfinity, float.NegativeInfinity, float.PositiveInfinity, float.PositiveInfinity);
            float minX = float.NegativeInfinity, minY = float.NegativeInfinity;
            float maxX = float.PositiveInfinity, maxY = float.PositiveInfinity;

            for (int i = 0; i < clipStack.Count; i++)
            {
                var contours = clipStack[i].Contours;
                if (contours == null || contours.Count != 1)
                    return false;
                var pts = contours[0];
                if (pts == null || pts.Count < 4)
                    return false;

                // Verify exact axis-aligned rectangle: every edge horizontal/vertical,
                // exactly 4 non-collinear corners (each at a rectangle corner), and polygon area == width * height.
                float rxMin = float.PositiveInfinity, ryMin = float.PositiveInfinity;
                float rxMax = float.NegativeInfinity, ryMax = float.NegativeInfinity;
                int n = pts.Count;
                double signedArea2 = 0.0;
                for (int p = 0; p < n; p++)
                {
                    Vector2 a = pts[p];
                    Vector2 b = pts[(p + 1) % n];
                    if (Mathf.Abs(a.x - b.x) > 1e-4f && Mathf.Abs(a.y - b.y) > 1e-4f)
                        return false;
                    if (a.x < rxMin) rxMin = a.x;
                    if (a.y < ryMin) ryMin = a.y;
                    if (a.x > rxMax) rxMax = a.x;
                    if (a.y > ryMax) ryMax = a.y;
                    signedArea2 += (double)a.x * b.y - (double)b.x * a.y;
                }

                int cornerCount = 0;
                for (int p = 0; p < n; p++)
                {
                    Vector2 prev = pts[(p - 1 + n) % n];
                    Vector2 cur = pts[p];
                    Vector2 next = pts[(p + 1) % n];
                    Vector2 d0 = cur - prev;
                    Vector2 d1 = next - cur;
                    if (d0.sqrMagnitude <= 1e-8f || d1.sqrMagnitude <= 1e-8f)
                        continue;
                    float cross = Mathf.Abs(d0.x * d1.y - d0.y * d1.x);
                    if (cross > 1e-4f)
                    {
                        // True corner: MUST lie at one of the 4 AABB corners (both onX AND onY)
                        bool onX = Mathf.Abs(cur.x - rxMin) <= 1e-4f || Mathf.Abs(cur.x - rxMax) <= 1e-4f;
                        bool onY = Mathf.Abs(cur.y - ryMin) <= 1e-4f || Mathf.Abs(cur.y - ryMax) <= 1e-4f;
                        if (!onX || !onY)
                            return false;
                        cornerCount++;
                    }
                }
                if (cornerCount != 4)
                    return false;

                double rectArea = (double)(rxMax - rxMin) * (rxMax > rxMin && ryMax > ryMin ? (ryMax - ryMin) : 0.0);
                double polyArea = Math.Abs(signedArea2) * 0.5;
                if (rectArea <= 1e-6 || Math.Abs(polyArea - rectArea) > rectArea * 1e-3 + 1e-4)
                    return false;

                if (rxMin > minX) minX = rxMin;
                if (ryMin > minY) minY = ryMin;
                if (rxMax < maxX) maxX = rxMax;
                if (ryMax < maxY) maxY = ryMax;
            }

            combined = Rect.MinMaxRect(minX, minY, maxX, maxY);
            return true;
        }

        private static void ClipTrianglesToRectChunked(
            Vector2[] localVerts,
            ushort[] localIndices,
            Matrix2D worldTransform,
            Rect clipRect,
            List<VectorClip.MeshChunk> outChunks)
        {
            if (clipRect.width <= 0f || clipRect.height <= 0f)
                return;

            var resVerts = new List<Vector2>(localVerts.Length);
            var resIdx = new List<ushort>(localIndices.Length);
            var polyA = new List<Vector2>(8);
            var polyB = new List<Vector2>(8);

            for (int i = 0; i < localIndices.Length; i += 3)
            {
                Vector2 a = worldTransform.MultiplyPoint(localVerts[localIndices[i]]);
                Vector2 b = worldTransform.MultiplyPoint(localVerts[localIndices[i + 1]]);
                Vector2 c = worldTransform.MultiplyPoint(localVerts[localIndices[i + 2]]);

                // Quick accept
                if (a.x >= clipRect.xMin && a.x <= clipRect.xMax && a.y >= clipRect.yMin && a.y <= clipRect.yMax &&
                    b.x >= clipRect.xMin && b.x <= clipRect.xMax && b.y >= clipRect.yMin && b.y <= clipRect.yMax &&
                    c.x >= clipRect.xMin && c.x <= clipRect.xMax && c.y >= clipRect.yMin && c.y <= clipRect.yMax)
                {
                    if (resVerts.Count + 3 > 60000)
                    {
                        outChunks.Add(new VectorClip.MeshChunk { Vertices = resVerts.ToArray(), Indices = resIdx.ToArray() });
                        resVerts.Clear();
                        resIdx.Clear();
                    }
                    ushort baseV = (ushort)resVerts.Count;
                    resVerts.Add(a);
                    resVerts.Add(b);
                    resVerts.Add(c);
                    resIdx.Add(baseV);
                    resIdx.Add((ushort)(baseV + 1));
                    resIdx.Add((ushort)(baseV + 2));
                    continue;
                }

                // Quick reject
                if (Mathf.Max(a.x, Mathf.Max(b.x, c.x)) < clipRect.xMin ||
                    Mathf.Min(a.x, Mathf.Min(b.x, c.x)) > clipRect.xMax ||
                    Mathf.Max(a.y, Mathf.Max(b.y, c.y)) < clipRect.yMin ||
                    Mathf.Min(a.y, Mathf.Min(b.y, c.y)) > clipRect.yMax)
                {
                    continue;
                }

                polyA.Clear();
                polyA.Add(a);
                polyA.Add(b);
                polyA.Add(c);

                ClipPolyEdge(polyA, polyB, 0, clipRect.xMin);
                ClipPolyEdge(polyB, polyA, 1, clipRect.xMax);
                ClipPolyEdge(polyA, polyB, 2, clipRect.yMin);
                ClipPolyEdge(polyB, polyA, 3, clipRect.yMax);

                if (polyA.Count >= 3)
                {
                    if (resVerts.Count + polyA.Count > 60000)
                    {
                        outChunks.Add(new VectorClip.MeshChunk { Vertices = resVerts.ToArray(), Indices = resIdx.ToArray() });
                        resVerts.Clear();
                        resIdx.Clear();
                    }
                    ushort baseV = (ushort)resVerts.Count;
                    for (int k = 0; k < polyA.Count; k++)
                        resVerts.Add(polyA[k]);
                    for (int k = 1; k < polyA.Count - 1; k++)
                    {
                        resIdx.Add(baseV);
                        resIdx.Add((ushort)(baseV + k));
                        resIdx.Add((ushort)(baseV + k + 1));
                    }
                }
            }

            if (resVerts.Count > 0 && resIdx.Count > 0)
            {
                outChunks.Add(new VectorClip.MeshChunk { Vertices = resVerts.ToArray(), Indices = resIdx.ToArray() });
            }
        }

        private static void ClipPolyEdge(List<Vector2> src, List<Vector2> dst, int edge, float bound)
        {
            dst.Clear();
            int n = src.Count;
            if (n == 0) return;

            Vector2 prev = src[n - 1];
            bool prevIn = IsInsideBound(prev, edge, bound);

            for (int i = 0; i < n; i++)
            {
                Vector2 cur = src[i];
                bool curIn = IsInsideBound(cur, edge, bound);

                if (curIn != prevIn)
                {
                    dst.Add(IntersectBound(prev, cur, edge, bound));
                }
                if (curIn)
                {
                    dst.Add(cur);
                }
                prev = cur;
                prevIn = curIn;
            }
        }

        private static bool IsInsideBound(Vector2 p, int edge, float bound)
        {
            switch (edge)
            {
                case 0: return p.x >= bound;
                case 1: return p.x <= bound;
                case 2: return p.y >= bound;
                default: return p.y <= bound;
            }
        }

        private static Vector2 IntersectBound(Vector2 a, Vector2 b, int edge, float bound)
        {
            if (edge <= 1)
            {
                float dx = b.x - a.x;
                float t = Mathf.Abs(dx) > 1e-8f ? (bound - a.x) / dx : 0f;
                return new Vector2(bound, a.y + t * (b.y - a.y));
            }
            else
            {
                float dy = b.y - a.y;
                float t = Mathf.Abs(dy) > 1e-8f ? (bound - a.y) / dy : 0f;
                return new Vector2(a.x + t * (b.x - a.x), bound);
            }
        }

        private static Geometry BuildGeometryEntry(
            Vector2[] verts,
            ushort[] indices,
            IFill fill,
            Matrix2D fillTransform,
            Matrix2D worldTransform,
            float worldOpacity,
            Rect unclippedLocalBounds)
        {
            Color col = Color.white;
            if (fill is SolidFill solid)
            {
                col = solid.Color;
                col.a *= solid.Opacity * worldOpacity;
            }
            else if (fill != null)
            {
                col = new Color(1f, 1f, 1f, fill.Opacity * worldOpacity);
            }

            return new Geometry
            {
                Vertices = verts,
                Indices = indices,
                Color = col,
                Fill = fill,
                FillTransform = fillTransform,
                WorldTransform = worldTransform,
                UnclippedBounds = unclippedLocalBounds,
                SettingIndex = 0
            };
        }
    }
}
