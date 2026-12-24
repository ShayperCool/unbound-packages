// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics.Geometry
{
    [Serializable]
    [DebuggerDisplay("{Normal}, {Distance}")]
    [Il2CppEagerStaticClassConstruction]
    public struct Plane
    {
        public float4 NormalAndDistance;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Plane(float coefficientA, float coefficientB, float coefficientC, float coefficientD)
        {
            NormalAndDistance = Normalize(new float4(coefficientA, coefficientB, coefficientC, coefficientD));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Plane(float3 normal, float distance)
        {
            NormalAndDistance = Normalize(new float4(normal, distance));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Plane(float3 normal, float3 pointInPlane)
            : this(normal, -math.dot(normal, pointInPlane))
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Plane(float3 vector1InPlane, float3 vector2InPlane, float3 pointInPlane)
            : this(math.cross(vector1InPlane, vector2InPlane), pointInPlane)
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Plane CreateFromUnitNormalAndDistance(float3 unitNormal, float distance)
        {
            return new Plane { NormalAndDistance = new float4(unitNormal, distance) };
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Plane CreateFromUnitNormalAndPointInPlane(float3 unitNormal, float3 pointInPlane)
        {
            return new Plane { NormalAndDistance = new float4(unitNormal, -math.dot(unitNormal, pointInPlane)) };
        }

        public float3 Normal
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => NormalAndDistance.xyz;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => NormalAndDistance.xyz = value;
        }

        public float Distance
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => NormalAndDistance.w;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => NormalAndDistance.w = value;
        }

        public Plane Flipped
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new Plane { NormalAndDistance = -NormalAndDistance };
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Plane Normalize(Plane plane)
        {
            return new Plane { NormalAndDistance = Normalize(plane.NormalAndDistance) };
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 Normalize(float4 planeCoefficients)
        {
            float recipLength = math.rsqrt(math.lengthsq(planeCoefficients.xyz));
            return planeCoefficients * recipLength;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float SignedDistanceToPoint(float3 point)
        {
            return math.dot(NormalAndDistance, new float4(point, 1.0f));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float3 Projection(float3 point)
        {
            return point - Normal * SignedDistanceToPoint(point);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float4(Plane plane) => plane.NormalAndDistance;
    }
}
