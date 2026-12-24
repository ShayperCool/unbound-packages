using System;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    public struct BezierCurve : IEquatable<BezierCurve>
    {
        public float3 P0;
        public float3 P1;
        public float3 P2;
        public float3 P3;

        public float3 Tangent0
        {
            get => P1 - P0;
            set => P1 = P0 + value;
        }

        public float3 Tangent1
        {
            get => P2 - P3;
            set => P2 = P3 + value;
        }

        public BezierCurve(float3 p0, float3 p1)
        {
            P0 = p0;
            P1 = math.lerp(p0, p1, 1f / 3f);
            P2 = math.lerp(p0, p1, 2f / 3f);
            P3 = p1;
        }

        public BezierCurve(float3 p0, float3 p1, float3 p2)
        {
            P0 = p0;
            P1 = (1f / 3f) * p0 + (2f / 3f) * p1;
            P2 = (1f / 3f) * p2 + (2f / 3f) * p1;
            P3 = p2;
        }

        public BezierCurve(float3 p0, float3 p1, float3 p2, float3 p3)
        {
            P0 = p0;
            P1 = p1;
            P2 = p2;
            P3 = p3;
        }

        public BezierCurve(BezierKnot a, BezierKnot b)
        {
            P0 = a.Position;
            P1 = a.Position + math.rotate(a.Rotation, a.TangentOut);
            P2 = b.Position + math.rotate(b.Rotation, b.TangentIn);
            P3 = b.Position;
        }

        public static BezierCurve FromTangent(float3 pointA, float3 tangentOutA, float3 pointB, float3 tangentInB)
        {
            return new BezierCurve(pointA, pointA + tangentOutA, pointB + tangentInB, pointB);
        }

        public BezierCurve GetInvertedCurve()
        {
            return new BezierCurve(P3, P2, P1, P0);
        }

        public BezierCurve Transform(float4x4 matrix)
        {
            return new BezierCurve(
                math.transform(matrix, P0),
                math.transform(matrix, P1),
                math.transform(matrix, P2),
                math.transform(matrix, P3));
        }

        public bool Equals(BezierCurve other)
        {
            return P0.Equals(other.P0) && P1.Equals(other.P1) && P2.Equals(other.P2) && P3.Equals(other.P3);
        }

        public override bool Equals(object obj)
        {
            return obj is BezierCurve other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = P0.GetHashCode();
                hash = (hash * 397) ^ P1.GetHashCode();
                hash = (hash * 397) ^ P2.GetHashCode();
                hash = (hash * 397) ^ P3.GetHashCode();
                return hash;
            }
        }

        public static bool operator ==(BezierCurve left, BezierCurve right) => left.Equals(right);
        public static bool operator !=(BezierCurve left, BezierCurve right) => !left.Equals(right);
    }
}
