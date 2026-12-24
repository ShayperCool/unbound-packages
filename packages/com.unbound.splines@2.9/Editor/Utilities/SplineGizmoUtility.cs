using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace UnityEditor.Splines
{
    public static class SplineGizmoUtility
    {
        public static void DrawGizmos(ISplineContainer container)
        {
            if (container?.Splines == null)
                return;

            var prevColor = Gizmos.color;
            Gizmos.color = SplineHandles.lineColor;

            Matrix4x4 l2w = Matrix4x4.identity;
            if (container is Component comp && comp != null)
                l2w = comp.transform.localToWorldMatrix;

            for (int s = 0; s < container.Splines.Count; s++)
            {
                var spline = container.Splines[s];
                if (spline == null || spline.Count < 2)
                    continue;

                const int steps = 24;
                Vector3 prev = l2w.MultiplyPoint3x4((Vector3)spline.EvaluatePosition(0f));
                for (int i = 1; i <= steps; i++)
                {
                    Vector3 cur = l2w.MultiplyPoint3x4((Vector3)spline.EvaluatePosition(i / (float)steps));
                    Gizmos.DrawLine(prev, cur);
                    prev = cur;
                }
            }

            Gizmos.color = prevColor;
        }

        [Obsolete("Use the overload that uses ISplineContainer")]
        public static void DrawGizmos(ISplineProvider provider)
        {
            if (provider == null)
                return;
            if (provider is ISplineContainer container)
                DrawGizmos(container);
        }
    }
}
