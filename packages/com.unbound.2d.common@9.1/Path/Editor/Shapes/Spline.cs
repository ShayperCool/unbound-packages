using System;
using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal struct Spline : IShape
    {
        public static Spline empty = new Spline
        {
            isOpenEnded = false,
            points = Array.Empty<Vector3>(),
        };

        public bool isOpenEnded;
        public Vector3[] points;

        bool IShape.isOpenEnded => isOpenEnded;

        ShapeType IShape.type => ShapeType.Spline;

        ControlPoint[] IShape.ToControlPoints()
        {
            if (points == null || points.Length == 0)
                return Array.Empty<ControlPoint>();

            int count = isOpenEnded ? (points.Length + 2) / 3 : points.Length / 3;
            if (count <= 0)
                return Array.Empty<ControlPoint>();

            var result = new ControlPoint[count];
            for (int i = 0; i < count; i++)
            {
                int baseIdx = i * 3;
                var cp = new ControlPoint
                {
                    position = points[baseIdx],
                    tangentMode = TangentMode.Broken,
                };
                if (baseIdx + 1 < points.Length)
                    cp.rightTangent = points[baseIdx + 1];
                int leftIdx = baseIdx - 1;
                if (leftIdx >= 0 && leftIdx < points.Length)
                    cp.leftTangent = points[leftIdx];
                else if (!isOpenEnded && points.Length >= 3)
                    cp.leftTangent = points[points.Length - 1];
                result[i] = cp;
            }
            return result;
        }
    }
}
