// Clean-room Unbound VectorGraphics Rectangle Helpers (MIT License)
using System.Collections.Generic;
using UnityEngine;

namespace Unity.VectorGraphics
{
    public static partial class VectorUtils
    {
        private const float CircleBezierKappa = 0.5522847498307933f;

        public static BezierContour BuildRectangleContour(
            Rect rect,
            Vector2 radiusTL,
            Vector2 radiusTR,
            Vector2 radiusBR,
            Vector2 radiusBL)
        {
            float halfW = rect.width * 0.5f;
            float halfH = rect.height * 0.5f;

            radiusTL.x = Mathf.Clamp(radiusTL.x, 0f, halfW);
            radiusTL.y = Mathf.Clamp(radiusTL.y, 0f, halfH);
            radiusTR.x = Mathf.Clamp(radiusTR.x, 0f, halfW);
            radiusTR.y = Mathf.Clamp(radiusTR.y, 0f, halfH);
            radiusBR.x = Mathf.Clamp(radiusBR.x, 0f, halfW);
            radiusBR.y = Mathf.Clamp(radiusBR.y, 0f, halfH);
            radiusBL.x = Mathf.Clamp(radiusBL.x, 0f, halfW);
            radiusBL.y = Mathf.Clamp(radiusBL.y, 0f, halfH);

            bool hasRadius =
                radiusTL.sqrMagnitude > Epsilon ||
                radiusTR.sqrMagnitude > Epsilon ||
                radiusBR.sqrMagnitude > Epsilon ||
                radiusBL.sqrMagnitude > Epsilon;

            float x0 = rect.xMin;
            float y0 = rect.yMin;
            float x1 = rect.xMax;
            float y1 = rect.yMax;

            if (!hasRadius)
            {
                var p0 = new Vector2(x0, y0);
                var p1 = new Vector2(x1, y0);
                var p2 = new Vector2(x1, y1);
                var p3 = new Vector2(x0, y1);

                var segs = new BezierPathSegment[4];
                segs[0] = MakeLinearPathSegment(p0, p1);
                segs[1] = MakeLinearPathSegment(p1, p2);
                segs[2] = MakeLinearPathSegment(p2, p3);
                segs[3] = MakeLinearPathSegment(p3, p0);
                return new BezierContour { Segments = segs, Closed = true };
            }

            // Clockwise contour in SVG coordinates: top-left -> top-right -> bottom-right -> bottom-left
            var list = new List<BezierPathSegment>(8);

            // Top edge: (x0 + rTL.x, y0) -> (x1 - rTR.x, y0)
            var topL = new Vector2(x0 + radiusTL.x, y0);
            var topR = new Vector2(x1 - radiusTR.x, y0);
            var rightT = new Vector2(x1, y0 + radiusTR.y);
            var rightB = new Vector2(x1, y1 - radiusBR.y);
            var botR = new Vector2(x1 - radiusBR.x, y1);
            var botL = new Vector2(x0 + radiusBL.x, y1);
            var leftB = new Vector2(x0, y1 - radiusBL.y);
            var leftT = new Vector2(x0, y0 + radiusTL.y);

            list.Add(MakeLinearPathSegment(topL, topR));
            if (radiusTR.x > Epsilon || radiusTR.y > Epsilon)
            {
                list.Add(new BezierPathSegment
                {
                    P0 = topR,
                    P1 = new Vector2(topR.x + radiusTR.x * CircleBezierKappa, y0),
                    P2 = new Vector2(x1, rightT.y - radiusTR.y * CircleBezierKappa)
                });
            }

            list.Add(MakeLinearPathSegment(rightT, rightB));
            if (radiusBR.x > Epsilon || radiusBR.y > Epsilon)
            {
                list.Add(new BezierPathSegment
                {
                    P0 = rightB,
                    P1 = new Vector2(x1, rightB.y + radiusBR.y * CircleBezierKappa),
                    P2 = new Vector2(botR.x + radiusBR.x * CircleBezierKappa, y1)
                });
            }

            list.Add(MakeLinearPathSegment(botR, botL));
            if (radiusBL.x > Epsilon || radiusBL.y > Epsilon)
            {
                list.Add(new BezierPathSegment
                {
                    P0 = botL,
                    P1 = new Vector2(botL.x - radiusBL.x * CircleBezierKappa, y1),
                    P2 = new Vector2(x0, leftB.y + radiusBL.y * CircleBezierKappa)
                });
            }

            list.Add(MakeLinearPathSegment(leftB, leftT));
            if (radiusTL.x > Epsilon || radiusTL.y > Epsilon)
            {
                list.Add(new BezierPathSegment
                {
                    P0 = leftT,
                    P1 = new Vector2(x0, leftT.y - radiusTL.y * CircleBezierKappa),
                    P2 = new Vector2(topL.x - radiusTL.x * CircleBezierKappa, y0)
                });
            }

            return new BezierContour { Segments = list.ToArray(), Closed = true };
        }

        private static BezierPathSegment MakeLinearPathSegment(Vector2 from, Vector2 to)
        {
            Vector2 d = to - from;
            return new BezierPathSegment
            {
                P0 = from,
                P1 = from + d * (1f / 3f),
                P2 = from + d * (2f / 3f)
            };
        }

        public static void MakeRectangleShape(Shape rectShape, Rect rect)
        {
            MakeRectangleShape(rectShape, rect, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        }

        public static void MakeRectangleShape(
            Shape rectShape,
            Rect rect,
            Vector2 radiusTL,
            Vector2 radiusTR,
            Vector2 radiusBR,
            Vector2 radiusBL)
        {
            if (rectShape == null)
                return;

            rectShape.Contours = new[] { BuildRectangleContour(rect, radiusTL, radiusTR, radiusBR, radiusBL) };
            rectShape.IsConvex = true;
        }
    }
}
