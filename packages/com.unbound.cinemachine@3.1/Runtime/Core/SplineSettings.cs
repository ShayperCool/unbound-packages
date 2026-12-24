using System;
using UnityEngine;
using UnityEngine.Splines;

namespace Unity.Cinemachine
{
    [Serializable]
    public partial struct SplineSettings
    {
        public SplineContainer Spline;
        public float Position;
        public PathIndexUnit Units;

        public void InvalidateCache() { }

        public void ChangeUnitPreservePosition(PathIndexUnit newUnits)
        {
            if (Units == newUnits)
                return;
            if (Spline != null && Spline.Spline != null && Spline.Spline.Count > 0)
            {
                float t = ToNormalized(Spline, Position, Units);
                Position = FromNormalized(Spline, t, newUnits);
            }
            Units = newUnits;
        }

        internal static float ToNormalized(SplineContainer container, float position, PathIndexUnit units)
        {
            if (container == null || container.Spline == null || container.Spline.Count == 0)
                return 0f;
            var spline = container.Spline;
            switch (units)
            {
                case PathIndexUnit.Normalized:
                    return spline.Closed ? Mathf.Repeat(position, 1f) : Mathf.Clamp01(position);
                case PathIndexUnit.Distance:
                {
                    float len = spline.GetLength();
                    if (len <= 0.0001f) return 0f;
                    float d = spline.Closed ? Mathf.Repeat(position, len) : Mathf.Clamp(position, 0f, len);
                    return d / len;
                }
                case PathIndexUnit.Knot:
                {
                    int n = spline.Count;
                    if (n <= 1) return 0f;
                    float denom = spline.Closed ? n : (n - 1);
                    float k = spline.Closed ? Mathf.Repeat(position, denom) : Mathf.Clamp(position, 0f, denom);
                    return k / denom;
                }
                default:
                    return Mathf.Clamp01(position);
            }
        }

        internal static float FromNormalized(SplineContainer container, float t, PathIndexUnit units)
        {
            if (container == null || container.Spline == null || container.Spline.Count == 0)
                return t;
            var spline = container.Spline;
            switch (units)
            {
                case PathIndexUnit.Normalized:
                    return t;
                case PathIndexUnit.Distance:
                    return t * spline.GetLength();
                case PathIndexUnit.Knot:
                    return t * (spline.Closed ? spline.Count : Mathf.Max(1, spline.Count - 1));
                default:
                    return t;
            }
        }
    }
}
