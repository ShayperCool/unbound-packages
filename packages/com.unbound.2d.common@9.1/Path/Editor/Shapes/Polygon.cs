using System;
using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal struct Polygon : IShape
    {
        public static Polygon empty = new Polygon
        {
            isOpenEnded = false,
            points = Array.Empty<Vector3>(),
        };

        public bool isOpenEnded;
        public Vector3[] points;

        bool IShape.isOpenEnded => isOpenEnded;

        ShapeType IShape.type => ShapeType.Polygon;

        ControlPoint[] IShape.ToControlPoints()
        {
            if (points == null || points.Length == 0)
                return Array.Empty<ControlPoint>();

            var result = new ControlPoint[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                result[i] = new ControlPoint
                {
                    position = points[i],
                    tangentMode = TangentMode.Linear,
                };
            }
            return result;
        }
    }
}
