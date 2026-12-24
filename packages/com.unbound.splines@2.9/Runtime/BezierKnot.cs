using System;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    [Serializable]
    public struct BezierKnot : IEquatable<BezierKnot>, ISerializationCallbackReceiver
    {
        public float3 Position;
        public float3 TangentIn;
        public float3 TangentOut;
        public quaternion Rotation;

        public BezierKnot(float3 position)
            : this(position, float3.zero, float3.zero, quaternion.identity)
        {
        }

        public BezierKnot(float3 position, float3 tangentIn, float3 tangentOut)
            : this(position, tangentIn, tangentOut, quaternion.identity)
        {
        }

        public BezierKnot(float3 position, float3 tangentIn, float3 tangentOut, quaternion rotation)
        {
            Position = position;
            TangentIn = tangentIn;
            TangentOut = tangentOut;
            Rotation = rotation;
        }

        public BezierKnot Transform(float4x4 matrix)
        {
            quaternion safeRot = math.lengthsq(Rotation.value) > 1e-12f ? math.normalize(Rotation) : quaternion.identity;

            float3 worldTanIn = math.rotate(matrix, math.rotate(safeRot, TangentIn));
            float3 worldTanOut = math.rotate(matrix, math.rotate(safeRot, TangentOut));

            quaternion matRot = MathUtility.ExtractOrthonormalRotation(matrix);
            quaternion newRot = math.mul(matRot, safeRot);
            newRot = math.lengthsq(newRot.value) > 1e-12f ? math.normalize(newRot) : quaternion.identity;

            quaternion invNewRot = math.inverse(newRot);
            return new BezierKnot(
                math.transform(matrix, Position),
                math.rotate(invNewRot, worldTanIn),
                math.rotate(invNewRot, worldTanOut),
                newRot);
        }

        public static BezierKnot operator +(BezierKnot knot, float3 rhs)
        {
            return new BezierKnot(knot.Position + rhs, knot.TangentIn, knot.TangentOut, knot.Rotation);
        }

        public static BezierKnot operator -(BezierKnot knot, float3 rhs)
        {
            return new BezierKnot(knot.Position - rhs, knot.TangentIn, knot.TangentOut, knot.Rotation);
        }

        public void OnBeforeSerialize()
        {
        }

        public void OnAfterDeserialize()
        {
            if (math.lengthsq(Rotation.value) <= 1e-12f || math.any(math.isnan(Rotation.value)))
                Rotation = quaternion.identity;
        }

        public override string ToString()
        {
            return $"{{{Position}, {TangentIn}, {TangentOut}, {Rotation}}}";
        }

        public bool Equals(BezierKnot other)
        {
            return Position.Equals(other.Position)
                && TangentIn.Equals(other.TangentIn)
                && TangentOut.Equals(other.TangentOut)
                && Rotation.Equals(other.Rotation);
        }

        public override bool Equals(object obj)
        {
            return obj is BezierKnot other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = Position.GetHashCode();
                hash = (hash * 397) ^ TangentIn.GetHashCode();
                hash = (hash * 397) ^ TangentOut.GetHashCode();
                hash = (hash * 397) ^ Rotation.GetHashCode();
                return hash;
            }
        }
    }
}
