// MIT License - Copyright (c) 2026 Unbound Contributors
using System.Collections.Generic;
using UnityEngine;

namespace Cinemachine
{
    /// <summary>
    /// Clean-room 2D polygon inward offsetting and half-plane clipping helper for CinemachineConfiner2D.
    /// </summary>
    internal static class ClipperLib
    {
        /// <summary>
        /// Computes an inward-offset polygon for a CCW simple polygon by offsetting each edge along
        /// its inward normal and intersecting adjacent offset edges (with miter clamping and
        /// Sutherland-Hodgman half-plane clipping for convex hulls / self-intersection cleanup).
        /// </summary>
        public static List<Vector2> OffsetPolygonInward(List<Vector2> ccwPoly, float inset)
        {
            if (ccwPoly == null || ccwPoly.Count < 3)
                return null;
            if (inset <= 0f)
                return new List<Vector2>(ccwPoly);

            int n = ccwPoly.Count;
            bool isConvex = true;
            for (int i = 0; i < n; ++i)
            {
                Vector2 a = ccwPoly[i];
                Vector2 b = ccwPoly[(i + 1) % n];
                Vector2 c = ccwPoly[(i + 2) % n];
                float cross = (b.x - a.x) * (c.y - b.y) - (b.y - a.y) * (c.x - b.x);
                if (cross < -1e-5f)
                {
                    isConvex = false;
                    break;
                }
            }

            // For convex polygons, exact half-plane intersection gives exact inward-offset polygon (or empty if collapsed)
            if (isConvex)
            {
                List<Vector2> subject = new List<Vector2>(ccwPoly);
                for (int i = 0; i < n && subject.Count >= 3; ++i)
                {
                    Vector2 a = ccwPoly[i];
                    Vector2 b = ccwPoly[(i + 1) % n];
                    Vector2 edge = b - a;
                    float len = edge.magnitude;
                    if (len < 1e-6f)
                        continue;
                    // Inward normal for CCW polygon is (-edge.y, edge.x) / len
                    Vector2 inwardNormal = new Vector2(-edge.y / len, edge.x / len);
                    Vector2 shiftedPoint = a + inwardNormal * inset;
                    subject = ClipPolygonAgainstHalfPlane(subject, shiftedPoint, inwardNormal);
                }
                return subject;
            }

            // General (concave) simple polygon: offset each edge inward and intersect adjacent lines
            List<Vector2> result = new List<Vector2>(n);
            for (int i = 0; i < n; ++i)
            {
                Vector2 prev = ccwPoly[(i + n - 1) % n];
                Vector2 curr = ccwPoly[i];
                Vector2 next = ccwPoly[(i + 1) % n];

                Vector2 e1 = curr - prev;
                Vector2 e2 = next - curr;
                float l1 = e1.magnitude;
                float l2 = e2.magnitude;
                if (l1 < 1e-6f || l2 < 1e-6f)
                    continue;

                Vector2 n1 = new Vector2(-e1.y / l1, e1.x / l1);
                Vector2 n2 = new Vector2(-e2.y / l2, e2.x / l2);

                Vector2 p1 = prev + n1 * inset;
                Vector2 p2 = curr + n2 * inset;

                float denom = e1.x * e2.y - e1.y * e2.x;
                if (Mathf.Abs(denom) < 1e-6f)
                {
                    result.Add(curr + n1 * inset);
                }
                else
                {
                    Vector2 diff = p2 - p1;
                    float t = (diff.x * e2.y - diff.y * e2.x) / denom;
                    Vector2 inter = p1 + e1 * t;
                    // Clamp extreme miter spikes
                    if ((inter - curr).sqrMagnitude > inset * inset * 16f)
                    {
                        Vector2 bisector = (n1 + n2);
                        if (bisector.sqrMagnitude > 1e-6f)
                            inter = curr + bisector.normalized * (inset * 2f);
                        else
                            inter = curr + n1 * inset;
                    }
                    result.Add(inter);
                }
            }
            return result;
        }

        private static List<Vector2> ClipPolygonAgainstHalfPlane(List<Vector2> poly, Vector2 planePoint, Vector2 planeNormal)
        {
            List<Vector2> output = new List<Vector2>(poly.Count);
            int n = poly.Count;
            if (n == 0)
                return output;

            Vector2 s = poly[n - 1];
            float ds = Vector2.Dot(s - planePoint, planeNormal);
            for (int i = 0; i < n; ++i)
            {
                Vector2 e = poly[i];
                float de = Vector2.Dot(e - planePoint, planeNormal);

                if (de >= 0f)
                {
                    if (ds < 0f)
                    {
                        float t = ds / (ds - de);
                        output.Add(s + (e - s) * t);
                    }
                    output.Add(e);
                }
                else if (ds >= 0f)
                {
                    float t = ds / (ds - de);
                    output.Add(s + (e - s) * t);
                }

                s = e;
                ds = de;
            }
            return output;
        }
    }
}
