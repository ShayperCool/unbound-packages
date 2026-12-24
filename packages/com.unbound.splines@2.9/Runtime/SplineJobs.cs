#if UNITY_BURST_ENABLED
using Unity.Burst;
#endif
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
#if UNITY_BURST_ENABLED
    [BurstCompile]
#endif
    public struct GetPosition : IJobParallelFor
    {
        [ReadOnly]
        public NativeSpline Spline;

        [WriteOnly]
        public NativeArray<float3> Positions;

        public void Execute(int index)
        {
            float t = Positions.Length > 1 ? index / (float)(Positions.Length - 1) : 0f;
            Positions[index] = Spline.EvaluatePosition(t);
        }
    }

    public struct GetPositionTangentNormal : IJobParallelFor
    {
        [ReadOnly]
        public NativeSpline Spline;

        [WriteOnly]
        public NativeArray<float3> Positions;

        [WriteOnly]
        public NativeArray<float3> Tangents;

        [WriteOnly]
        public NativeArray<float3> Normals;

        public void Execute(int index)
        {
            float t = Positions.Length > 1 ? index / (float)(Positions.Length - 1) : 0f;
            Spline.Evaluate(t, out float3 pos, out float3 tan, out float3 up);
            Positions[index] = pos;
            Tangents[index] = tan;
            Normals[index] = up;
        }
    }

    public static class SplineJobs
    {
        public static void EvaluatePosition<T>(T spline, NativeArray<float3> positions)
            where T : ISpline
        {
            using (var native = new NativeSpline(spline, Allocator.TempJob))
            {
                EvaluatePosition(native, positions);
            }
        }

        public static void EvaluatePosition(NativeSpline spline, NativeArray<float3> positions)
        {
            var job = new GetPosition
            {
                Spline = spline,
                Positions = positions
            };
            job.Schedule(positions.Length, 1).Complete();
        }

        public static void EvaluatePositionTangentNormal<T>(
            T spline,
            NativeArray<float3> positions,
            NativeArray<float3> tangents,
            NativeArray<float3> normals)
            where T : ISpline
        {
            using (var native = new NativeSpline(spline, cacheUpVectors: true, allocator: Allocator.TempJob))
            {
                EvaluatePositionTangentNormal(native, positions, tangents, normals);
            }
        }

        public static void EvaluatePositionTangentNormal(
            NativeSpline spline,
            NativeArray<float3> positions,
            NativeArray<float3> tangents,
            NativeArray<float3> normals)
        {
            var job = new GetPositionTangentNormal
            {
                Spline = spline,
                Positions = positions,
                Tangents = tangents,
                Normals = normals
            };
            job.Schedule(positions.Length, 1).Complete();
        }
    }
}
