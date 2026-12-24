// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics.Geometry
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public struct MinMaxAABB : IEquatable<MinMaxAABB>
    {
        public float3 Min;
        public float3 Max;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public MinMaxAABB(float3 min, float3 max)
        {
            Min = min;
            Max = max;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static MinMaxAABB CreateFromCenterAndExtents(float3 center, float3 extents) =>
            CreateFromCenterAndHalfExtents(center, extents * 0.5f);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static MinMaxAABB CreateFromCenterAndHalfExtents(float3 center, float3 halfExtents) =>
            new MinMaxAABB(center - halfExtents, center + halfExtents);

        public float3 Extents
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Max - Min;
        }

        public float3 HalfExtents
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (Max - Min) * 0.5f;
        }

        public float3 Center
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (Max + Min) * 0.5f;
        }

        public bool IsValid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => math.all(Min <= Max);
        }

        public float SurfaceArea
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                float3 diff = Max - Min;
                return 2.0f * math.dot(diff, diff.yzx);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Contains(float3 point) => math.all(point >= Min & point <= Max);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Contains(MinMaxAABB aabb) => math.all((Min <= aabb.Min) & (Max >= aabb.Max));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Overlaps(MinMaxAABB aabb) => math.all(Max >= aabb.Min & Min <= aabb.Max);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Expand(float signedDistance)
        {
            Min -= signedDistance;
            Max += signedDistance;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Encapsulate(MinMaxAABB aabb)
        {
            Min = math.min(Min, aabb.Min);
            Max = math.max(Max, aabb.Max);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Encapsulate(float3 point)
        {
            Min = math.min(Min, point);
            Max = math.max(Max, point);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(MinMaxAABB other) => Min.Equals(other.Min) && Max.Equals(other.Max);

        public override string ToString() => string.Format("MinMaxAABB({0}, {1})", Min, Max);
    }

    public static partial class Math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static MinMaxAABB Transform(RigidTransform transform, MinMaxAABB aabb)
        {
            float3 halfExtents = aabb.HalfExtents;
            float3 rotatedHalfExtents =
                math.abs(math.rotate(transform.rot, new float3(halfExtents.x, 0f, 0f))) +
                math.abs(math.rotate(transform.rot, new float3(0f, halfExtents.y, 0f))) +
                math.abs(math.rotate(transform.rot, new float3(0f, 0f, halfExtents.z)));
            float3 transformedCenter = math.transform(transform, aabb.Center);
            return MinMaxAABB.CreateFromCenterAndHalfExtents(transformedCenter, rotatedHalfExtents);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static MinMaxAABB Transform(float4x4 transform, MinMaxAABB aabb)
        {
            MinMaxAABB linear = Transform(new float3x3(transform), aabb);
            linear.Min += transform.c3.xyz;
            linear.Max += transform.c3.xyz;
            return linear;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static MinMaxAABB Transform(float3x3 transform, MinMaxAABB aabb)
        {
            float3 t1 = transform.c0 * aabb.Min.xxx;
            float3 t2 = transform.c0 * aabb.Max.xxx;
            bool3 minMask = t1 < t2;
            MinMaxAABB transformed = new MinMaxAABB(math.select(t2, t1, minMask), math.select(t2, t1, !minMask));

            t1 = transform.c1 * aabb.Min.yyy;
            t2 = transform.c1 * aabb.Max.yyy;
            minMask = t1 < t2;
            transformed.Min += math.select(t2, t1, minMask);
            transformed.Max += math.select(t2, t1, !minMask);

            t1 = transform.c2 * aabb.Min.zzz;
            t2 = transform.c2 * aabb.Max.zzz;
            minMask = t1 < t2;
            transformed.Min += math.select(t2, t1, minMask);
            transformed.Max += math.select(t2, t1, !minMask);

            return transformed;
        }
    }
}
