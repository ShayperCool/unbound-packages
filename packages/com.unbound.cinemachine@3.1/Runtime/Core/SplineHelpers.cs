using UnityEngine;

namespace Unity.Cinemachine
{
    public static partial class SplineHelpers
    {
        public static float Bezier3(float t, float p0, float p1, float p2, float p3)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            return u * u * u * p0
                + 3f * u * u * t * p1
                + 3f * u * t * t * p2
                + t * t * t * p3;
        }

        public static Vector3 Bezier3(float t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            return u * u * u * p0
                + 3f * u * u * t * p1
                + 3f * u * t * t * p2
                + t * t * t * p3;
        }

        public static float BezierTangent3(float t, float p0, float p1, float p2, float p3)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            return 3f * u * u * (p1 - p0)
                + 6f * u * t * (p2 - p1)
                + 3f * t * t * (p3 - p2);
        }

        public static Vector3 BezierTangent3(float t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            return 3f * u * u * (p1 - p0)
                + 6f * u * t * (p2 - p1)
                + 3f * t * t * (p3 - p2);
        }

        /// <summary>
        /// Evaluates a 3-ring orbit rig at normalized vertical parameter <paramref name="t"/> in [0, 1]
        /// (0 = Bottom, 0.5 = Center, 1 = Top), blending continuously from piecewise linear at
        /// <c>SplineCurvature == 0</c> to a C2-smooth natural cubic spline at <c>SplineCurvature == 1</c>.
        /// </summary>
        internal static void EvaluateThreeRing(
            in Cinemachine3OrbitRig.Settings orbits,
            float t,
            out float radius,
            out float height)
        {
            t = Mathf.Clamp01(t);
            float curvature = Mathf.Clamp01(orbits.SplineCurvature);
            radius = EvaluateThreeKnotSpline(orbits.Bottom.Radius, orbits.Center.Radius, orbits.Top.Radius, curvature, t);
            height = EvaluateThreeKnotSpline(orbits.Bottom.Height, orbits.Center.Height, orbits.Top.Height, curvature, t);
        }

        private static float EvaluateThreeKnotSpline(float p0, float p1, float p2, float curvature, float t)
        {
            if (t <= 0.5f)
            {
                float u = t * 2f;
                if (curvature <= 0.0001f)
                    return Mathf.Lerp(p0, p1, u);

                float linSlope = p1 - p0;
                float m1 = 0.5f * (p2 - p0);
                float m0 = 1.5f * linSlope - 0.5f * m1;
                float c0 = p0 + Mathf.Lerp(linSlope, m0, curvature) * (1f / 3f);
                float c1 = p1 - Mathf.Lerp(linSlope, m1, curvature) * (1f / 3f);
                return Bezier3(u, p0, c0, c1, p1);
            }
            else
            {
                float u = (t - 0.5f) * 2f;
                if (curvature <= 0.0001f)
                    return Mathf.Lerp(p1, p2, u);

                float linSlope = p2 - p1;
                float m1 = 0.5f * (p2 - p0);
                float m2 = 1.5f * linSlope - 0.5f * m1;
                float c2 = p1 + Mathf.Lerp(linSlope, m1, curvature) * (1f / 3f);
                float c3 = p2 - Mathf.Lerp(linSlope, m2, curvature) * (1f / 3f);
                return Bezier3(u, p1, c2, c3, p2);
            }
        }
    }
}
