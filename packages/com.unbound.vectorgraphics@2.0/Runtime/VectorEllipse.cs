// Clean-room Unbound VectorGraphics Circle & Ellipse Helpers (MIT License)
using UnityEngine;

namespace Unity.VectorGraphics
{
    public static partial class VectorUtils
    {
        public static void MakeCircleShape(Shape circleShape, Vector2 pos, float radius)
        {
            MakeEllipseShape(circleShape, pos, radius, radius);
        }

        public static void MakeEllipseShape(Shape ellipseShape, Vector2 pos, float radiusX, float radiusY)
        {
            if (ellipseShape == null)
                return;

            float rx = Mathf.Max(0f, radiusX);
            float ry = Mathf.Max(0f, radiusY);
            float kx = rx * CircleBezierKappa;
            float ky = ry * CircleBezierKappa;

            var segs = new BezierPathSegment[4];
            // Right -> Bottom -> Left -> Top
            segs[0] = new BezierPathSegment
            {
                P0 = new Vector2(pos.x + rx, pos.y),
                P1 = new Vector2(pos.x + rx, pos.y + ky),
                P2 = new Vector2(pos.x + kx, pos.y + ry)
            };
            segs[1] = new BezierPathSegment
            {
                P0 = new Vector2(pos.x, pos.y + ry),
                P1 = new Vector2(pos.x - kx, pos.y + ry),
                P2 = new Vector2(pos.x - rx, pos.y + ky)
            };
            segs[2] = new BezierPathSegment
            {
                P0 = new Vector2(pos.x - rx, pos.y),
                P1 = new Vector2(pos.x - rx, pos.y - ky),
                P2 = new Vector2(pos.x - kx, pos.y - ry)
            };
            segs[3] = new BezierPathSegment
            {
                P0 = new Vector2(pos.x, pos.y - ry),
                P1 = new Vector2(pos.x + kx, pos.y - ry),
                P2 = new Vector2(pos.x + rx, pos.y - ky)
            };

            ellipseShape.Contours = new[]
            {
                new BezierContour { Segments = segs, Closed = true }
            };
            ellipseShape.IsConvex = true;
        }
    }
}
