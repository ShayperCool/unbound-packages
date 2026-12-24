using System.Collections.Generic;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    public static class SplineFactory
    {
        private const float CircleKappa = 0.5522847498f; // 4/3 * (sqrt(2) - 1)

        public static Spline CreateLinear(IList<float3> positions, bool closed = false)
        {
            if (positions == null)
                return new Spline(0, closed);

            var spline = new Spline(positions.Count, closed);
            for (int i = 0; i < positions.Count; i++)
                spline.Add(new BezierKnot(positions[i]), TangentMode.Linear);
            return spline;
        }

        public static Spline CreateLinear(IList<float3> positions, IList<quaternion> rotations, bool closed = false)
        {
            if (positions == null)
                return new Spline(0, closed);

            var spline = new Spline(positions.Count, closed);
            for (int i = 0; i < positions.Count; i++)
            {
                quaternion rot = (rotations != null && i < rotations.Count) ? rotations[i] : quaternion.identity;
                spline.Add(new BezierKnot(positions[i], float3.zero, float3.zero, rot), TangentMode.Linear);
            }
            return spline;
        }

        public static Spline CreateCatmullRom(IList<float3> positions, bool closed = false)
        {
            if (positions == null)
                return new Spline(0, closed);

            var spline = new Spline(positions.Count, closed);
            for (int i = 0; i < positions.Count; i++)
                spline.Add(new BezierKnot(positions[i]), TangentMode.AutoSmooth, SplineUtility.CatmullRomTension);
            return spline;
        }

        public static Spline CreateSquare(float size)
        {
            float half = size * 0.5f;
            var positions = new float3[]
            {
                new float3(-half, 0f, -half),
                new float3(-half, 0f, half),
                new float3(half, 0f, half),
                new float3(half, 0f, -half)
            };
            return CreateLinear(positions, true);
        }

        public static Spline CreateRoundedSquare(float radius, float rounding)
        {
            float half = radius * 0.5f;
            float tanLen = math.clamp(rounding, 0f, 1f) * half;

            var spline = new Spline(4, true);
            spline.Add(new BezierKnot(new float3(-half, 0f, -half), new float3(tanLen, 0f, 0f), new float3(0f, 0f, tanLen)), TangentMode.Broken);
            spline.Add(new BezierKnot(new float3(-half, 0f, half), new float3(0f, 0f, -tanLen), new float3(tanLen, 0f, 0f)), TangentMode.Broken);
            spline.Add(new BezierKnot(new float3(half, 0f, half), new float3(-tanLen, 0f, 0f), new float3(0f, 0f, -tanLen)), TangentMode.Broken);
            spline.Add(new BezierKnot(new float3(half, 0f, -half), new float3(0f, 0f, tanLen), new float3(-tanLen, 0f, 0f)), TangentMode.Broken);
            return spline;
        }

        public static Spline CreateRoundedCornerSquare(float size, float cornerRadius)
        {
            float half = size * 0.5f;
            float r = math.clamp(cornerRadius, 0f, half);
            float inner = half - r;
            float k = r * CircleKappa;

            var spline = new Spline(8, true);
            // Bottom-left corner
            spline.Add(new BezierKnot(new float3(-inner, 0f, -half), float3.zero, new float3(-k, 0f, 0f)), TangentMode.Broken);
            spline.Add(new BezierKnot(new float3(-half, 0f, -inner), new float3(0f, 0f, -k), float3.zero), TangentMode.Broken);
            // Top-left corner
            spline.Add(new BezierKnot(new float3(-half, 0f, inner), float3.zero, new float3(0f, 0f, k)), TangentMode.Broken);
            spline.Add(new BezierKnot(new float3(-inner, 0f, half), new float3(-k, 0f, 0f), float3.zero), TangentMode.Broken);
            // Top-right corner
            spline.Add(new BezierKnot(new float3(inner, 0f, half), float3.zero, new float3(k, 0f, 0f)), TangentMode.Broken);
            spline.Add(new BezierKnot(new float3(half, 0f, inner), new float3(0f, 0f, k), float3.zero), TangentMode.Broken);
            // Bottom-right corner
            spline.Add(new BezierKnot(new float3(half, 0f, -inner), float3.zero, new float3(0f, 0f, -k)), TangentMode.Broken);
            spline.Add(new BezierKnot(new float3(inner, 0f, -half), new float3(k, 0f, 0f), float3.zero), TangentMode.Broken);
            return spline;
        }

        public static Spline CreateCircle(float radius)
        {
            float k = radius * CircleKappa;
            var spline = new Spline(4, true);

            spline.Add(
                new BezierKnot(
                    new float3(-radius, 0f, 0f),
                    new float3(0f, 0f, -k),
                    new float3(0f, 0f, k),
                    quaternion.identity),
                TangentMode.Mirrored);
            spline.Add(
                new BezierKnot(
                    new float3(0f, 0f, radius),
                    new float3(-k, 0f, 0f),
                    new float3(k, 0f, 0f),
                    quaternion.identity),
                TangentMode.Mirrored);
            spline.Add(
                new BezierKnot(
                    new float3(radius, 0f, 0f),
                    new float3(0f, 0f, k),
                    new float3(0f, 0f, -k),
                    quaternion.identity),
                TangentMode.Mirrored);
            spline.Add(
                new BezierKnot(
                    new float3(0f, 0f, -radius),
                    new float3(k, 0f, 0f),
                    new float3(-k, 0f, 0f),
                    quaternion.identity),
                TangentMode.Mirrored);

            return spline;
        }

        public static Spline CreateHelix(float radius, float height, int revolutions)
        {
            int revs = math.max(1, revolutions);
            int halfTurns = revs * 2;
            int knotCount = halfTurns + 1;
            float dyPerHalfTurn = height / halfTurns;
            float horizTan = (4f / 3f) * radius;
            float vertTan = dyPerHalfTurn / 3f;

            var spline = new Spline(knotCount, false);
            for (int i = 0; i < knotCount; i++)
            {
                bool isOdd = (i & 1) == 1;
                float sign = isOdd ? -1f : 1f;
                float3 pos = new float3(sign * radius, i * dyPerHalfTurn, 0f);
                float3 tanOut = new float3(0f, vertTan, sign * horizTan);
                float3 tanIn = -tanOut;
                spline.Add(new BezierKnot(pos, tanIn, tanOut, quaternion.identity), TangentMode.Mirrored);
            }
            return spline;
        }

        public static Spline CreatePolygon(float edgeSize, int sides)
        {
            sides = math.max(3, sides);
            float circumRadius = edgeSize / (2f * math.sin(math.PI / sides));
            var positions = new float3[sides];
            float step = (2f * math.PI) / sides;
            for (int i = 0; i < sides; i++)
            {
                float angle = i * step;
                positions[i] = new float3(math.cos(angle) * circumRadius, 0f, math.sin(angle) * circumRadius);
            }
            return CreateLinear(positions, true);
        }

        public static Spline CreateStarPolygon(float edgeSize, int corners, float concavity)
        {
            corners = math.max(3, corners);
            float c = math.clamp(concavity, 0.01f, 1f);
            float outerRadius = edgeSize / (2f * math.sin(math.PI / corners));
            float innerRadius = outerRadius * c;

            int total = corners * 2;
            var positions = new float3[total];
            float step = math.PI / corners;
            for (int i = 0; i < total; i++)
            {
                float angle = i * step;
                float r = (i & 1) == 0 ? outerRadius : innerRadius;
                positions[i] = new float3(math.cos(angle) * r, 0f, math.sin(angle) * r);
            }
            return CreateLinear(positions, true);
        }
    }
}
