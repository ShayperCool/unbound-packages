// MIT License - Copyright (c) 2026 Unbound Contributors
using System.Collections.Generic;
using UnityEngine;

namespace Cinemachine
{
    /// <summary>
    /// Clean-room 2D polygon geometry & inward-offset engine for CinemachineConfiner2D.
    /// Supports convex and concave simple polygons and multi-path polygons (e.g. CompositeCollider2D).
    /// </summary>
    internal class ConfinerOven
    {
        public struct BakedSolution
        {
            private readonly float m_FrustumSizeIntSpace;
            private readonly AspectStretcher m_AspectStretcher;
            private readonly bool m_HasBones;
            private readonly List<List<Vector2>> m_OriginalPolygon;
            private readonly List<List<Vector2>> m_Solution;

            public BakedSolution(
                float aspectRatio,
                float frustumHeight,
                bool hasBones,
                List<List<Vector2>> originalPolygon,
                List<List<Vector2>> solution)
            {
                m_AspectStretcher = new AspectStretcher(aspectRatio, 0f);
                m_FrustumSizeIntSpace = frustumHeight;
                m_HasBones = hasBones;
                m_OriginalPolygon = originalPolygon;
                m_Solution = solution;
            }

            public bool IsValid()
            {
                return m_Solution != null && m_Solution.Count > 0;
            }

            public Vector2 ConfinePoint(in Vector2 pointToConfine)
            {
                if (m_Solution == null || m_Solution.Count == 0)
                    return pointToConfine;

                Vector2 p = m_AspectStretcher.Stretch(pointToConfine);

                // Check if inside any shrunk polygon path
                for (int i = 0; i < m_Solution.Count; ++i)
                {
                    var path = m_Solution[i];
                    if (path != null && path.Count >= 3 && PointInPolygon(p, path))
                        return pointToConfine;
                }

                // Outside: project onto closest point on all shrunk polygon edges/points
                Vector2 best = p;
                float bestSqrDist = float.MaxValue;
                for (int i = 0; i < m_Solution.Count; ++i)
                {
                    var path = m_Solution[i];
                    if (path == null || path.Count == 0)
                        continue;
                    if (path.Count == 1)
                    {
                        float d2 = (p - path[0]).sqrMagnitude;
                        if (d2 < bestSqrDist)
                        {
                            bestSqrDist = d2;
                            best = path[0];
                        }
                        continue;
                    }
                    int count = path.Count;
                    for (int j = 0; j < count; ++j)
                    {
                        Vector2 a = path[j];
                        Vector2 b = path[(j + 1) % count];
                        Vector2 closest = ClosestPointOnSegment2D(p, a, b);
                        float d2 = (p - closest).sqrMagnitude;
                        if (d2 < bestSqrDist)
                        {
                            bestSqrDist = d2;
                            best = closest;
                        }
                    }
                }

                return m_AspectStretcher.Unstretch(best);
            }
        }

        private readonly struct AspectStretcher
        {
            public readonly float Aspect;
            private readonly float m_InverseAspect;
            private readonly float m_CenterX;

            public AspectStretcher(float aspect, float centerX)
            {
                Aspect = aspect > 0.0001f ? aspect : 1f;
                m_InverseAspect = 1f / Aspect;
                m_CenterX = centerX;
            }

            public Vector2 Stretch(Vector2 p)
            {
                return new Vector2((p.x - m_CenterX) * m_InverseAspect + m_CenterX, p.y);
            }

            public Vector2 Unstretch(Vector2 p)
            {
                return new Vector2((p.x - m_CenterX) * Aspect + m_CenterX, p.y);
            }
        }

        private List<List<Vector2>> m_OriginalPolygon;
        private List<List<Vector2>> m_StretchedPolygon;
        private AspectStretcher m_AspectStretcher;
        private float m_MinFrustumHeightWithBones;
        private Rect m_PolygonRect;

        public enum BakingState
        {
            BAKING = 0,
            BAKED = 1,
            TIMEOUT = 2
        }

        public BakingState State { get; private set; }
        public float bakeProgress;

        public ConfinerOven(in List<List<Vector2>> inputPath, in float aspectRatio, float maxFrustumHeight)
        {
            Initialize(inputPath, aspectRatio, maxFrustumHeight);
        }

        private void Initialize(in List<List<Vector2>> inputPath, in float aspectRatio, float maxFrustumHeight)
        {
            State = BakingState.BAKED;
            bakeProgress = 1f;
            m_OriginalPolygon = new List<List<Vector2>>();
            m_StretchedPolygon = new List<List<Vector2>>();

            if (inputPath == null || inputPath.Count == 0)
                return;

            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < inputPath.Count; ++i)
            {
                var p = inputPath[i];
                if (p == null || p.Count < 3)
                    continue;
                var copy = new List<Vector2>(p.Count);
                for (int j = 0; j < p.Count; ++j)
                {
                    Vector2 v = p[j];
                    copy.Add(v);
                    if (v.x < minX) minX = v.x;
                    if (v.x > maxX) maxX = v.x;
                    if (v.y < minY) minY = v.y;
                    if (v.y > maxY) maxY = v.y;
                }
                m_OriginalPolygon.Add(copy);
            }

            m_PolygonRect = Rect.MinMaxRect(minX, minY, maxX, maxY);
            m_AspectStretcher = new AspectStretcher(aspectRatio, 0f);
            m_MinFrustumHeightWithBones = maxFrustumHeight;

            for (int i = 0; i < m_OriginalPolygon.Count; ++i)
            {
                var src = m_OriginalPolygon[i];
                var stretched = new List<Vector2>(src.Count);
                for (int j = 0; j < src.Count; ++j)
                    stretched.Add(m_AspectStretcher.Stretch(src[j]));
                // Ensure counter-clockwise orientation
                if (SignedArea(stretched) < 0f)
                    stretched.Reverse();
                m_StretchedPolygon.Add(stretched);
            }
        }

        public BakedSolution GetBakedSolution(float frustumHeight, float padding = 0f)
        {
            var shrunkPaths = new List<List<Vector2>>(m_StretchedPolygon.Count);
            float inset = Mathf.Max(0f, frustumHeight);
            float safePadding = Mathf.Max(0f, padding);

            for (int i = 0; i < m_StretchedPolygon.Count; ++i)
            {
                var poly = m_StretchedPolygon[i];
                if (poly == null || poly.Count < 3)
                    continue;

                if (inset <= 0.0001f)
                {
                    shrunkPaths.Add(new List<Vector2>(poly));
                    continue;
                }

                List<Vector2> insetPoly = ClipperLib.OffsetPolygonInward(poly, inset);
                if (insetPoly != null && insetPoly.Count >= 3 && SignedArea(insetPoly) > 0.0001f)
                {
                    shrunkPaths.Add(insetPoly);
                }
                else if (safePadding > 0.0001f)
                {
                    // Collapsed below frustum size: back off by padding (or find largest surviving inset up to padding)
                    float paddedInset = Mathf.Max(0f, inset - safePadding);
                    List<Vector2> paddedPoly = paddedInset <= 0.0001f
                        ? new List<Vector2>(poly)
                        : ClipperLib.OffsetPolygonInward(poly, paddedInset);
                    if (paddedPoly != null && paddedPoly.Count >= 3 && SignedArea(paddedPoly) > 0.0001f)
                        shrunkPaths.Add(paddedPoly);
                    else
                        shrunkPaths.Add(new List<Vector2> { ComputeCentroid(poly) });
                }
                else
                {
                    // Collapsed below frustum size: clamp to polygon centroid
                    Vector2 centroid = ComputeCentroid(poly);
                    shrunkPaths.Add(new List<Vector2> { centroid });
                }
            }

            return new BakedSolution(m_AspectStretcher.Aspect, frustumHeight, false, m_OriginalPolygon, shrunkPaths);
        }

        internal static float SignedArea(List<Vector2> poly)
        {
            float area = 0f;
            int n = poly.Count;
            for (int i = 0; i < n; ++i)
            {
                Vector2 a = poly[i];
                Vector2 b = poly[(i + 1) % n];
                area += (a.x * b.y - b.x * a.y);
            }
            return area * 0.5f;
        }

        internal static Vector2 ComputeCentroid(List<Vector2> poly)
        {
            if (poly == null || poly.Count == 0)
                return Vector2.zero;
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < poly.Count; ++i)
                sum += poly[i];
            return sum / poly.Count;
        }

        internal static bool PointInPolygon(Vector2 pt, List<Vector2> poly)
        {
            bool inside = false;
            int n = poly.Count;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 pi = poly[i];
                Vector2 pj = poly[j];
                if (((pi.y > pt.y) != (pj.y > pt.y)) &&
                    (pt.x < (pj.x - pi.x) * (pt.y - pi.y) / (pj.y - pi.y + 1e-12f) + pi.x))
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        internal static Vector2 ClosestPointOnSegment2D(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float sqrLen = ab.sqrMagnitude;
            if (sqrLen < 1e-8f)
                return a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / sqrLen);
            return a + ab * t;
        }
    }
}
