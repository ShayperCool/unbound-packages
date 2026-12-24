using Unity.Burst;
using Unity.Collections;

namespace UnityEngine.Animations.Rigging
{
    [BurstCompile]
    public struct MultiPositionConstraintJob : IWeightedAnimationJob
    {
        private const float k_MinWeight = 1e-5f;

        public ReadWriteTransformHandle driven;
        public ReadOnlyTransformHandle drivenParent;
        public Vector3Property drivenOffset;
        public NativeArray<ReadOnlyTransformHandle> sourceTransforms;
        public NativeArray<PropertyStreamHandle> sourceWeights;
        public NativeArray<Vector3> sourceOffsets;
        public NativeArray<float> weightBuffer;
        public Vector3 axesMask;

        public FloatProperty jobWeight { get; set; }

        public void ProcessRootMotion(AnimationStream stream)
        {
        }

        public void ProcessAnimation(AnimationStream stream)
        {
            float w = jobWeight.Get(stream);
            if (w <= 0f)
            {
                AnimationRuntimeUtils.PassThrough(stream, driven);
                return;
            }

            AnimationStreamHandleUtility.ReadFloats(stream, sourceWeights, weightBuffer);
            float sumWeights = AnimationRuntimeUtils.Sum(weightBuffer);
            if (sumWeights < k_MinWeight)
            {
                AnimationRuntimeUtils.PassThrough(stream, driven);
                return;
            }

            float weightScale = sumWeights > 1f ? 1f / sumWeights : 1f;
            Vector3 currentWPos = driven.GetPosition(stream);
            Vector3 accumPos = currentWPos;

            int count = sourceTransforms.Length;
            for (int i = 0; i < count; i++)
            {
                float nw = weightBuffer[i] * weightScale;
                if (nw < k_MinWeight)
                    continue;

                Vector3 srcPos = sourceTransforms[i].GetPosition(stream) + sourceOffsets[i];
                accumPos += (srcPos - currentWPos) * nw;
            }

            Vector3 offset = drivenOffset.Get(stream);
            if (drivenParent.IsValid(stream))
            {
                drivenParent.GetGlobalTR(stream, out Vector3 parentPos, out Quaternion parentRot);
                var parentTx = new AffineTransform(parentPos, parentRot);
                Vector3 localAccum = parentTx.InverseTransform(accumPos);
                Vector3 localCurrent = parentTx.InverseTransform(currentWPos);
                localAccum = AnimationRuntimeUtils.Lerp(localCurrent, localAccum, axesMask) + offset;
                accumPos = parentTx.Transform(localAccum);
            }
            else
            {
                accumPos = AnimationRuntimeUtils.Lerp(currentWPos, accumPos, axesMask) + offset;
            }

            driven.SetPosition(stream, Vector3.Lerp(currentWPos, accumPos, w));
        }
    }

    public class MultiPositionConstraintJobBinder<T> : AnimationJobBinder<MultiPositionConstraintJob, T>
        where T : struct, IAnimationJobData, IMultiPositionConstraintData
    {
        public override MultiPositionConstraintJob Create(Animator animator, ref T data, Component component)
        {
            WeightedTransformArray sourceObjects = data.sourceObjects;
            int count = sourceObjects.Count;

            var job = default(MultiPositionConstraintJob);
            try
            {
                job.driven = ReadWriteTransformHandle.Bind(animator, data.constrainedObject);
                job.drivenOffset = Vector3Property.Bind(animator, component, data.offsetVector3Property);
                job.axesMask = new Vector3(
                    data.constrainedXAxis ? 1f : 0f,
                    data.constrainedYAxis ? 1f : 0f,
                    data.constrainedZAxis ? 1f : 0f);

                if (data.constrainedObject.parent != null)
                    job.drivenParent = ReadOnlyTransformHandle.Bind(animator, data.constrainedObject.parent);

                job.sourceOffsets = new NativeArray<Vector3>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                job.weightBuffer = new NativeArray<float>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);

                WeightedTransformArrayBinder.BindReadOnlyTransforms(animator, component, sourceObjects, out job.sourceTransforms);
                WeightedTransformArrayBinder.BindWeights(animator, component, sourceObjects, data.sourceObjectsProperty, out job.sourceWeights);

                Vector3 drivenPos = data.constrainedObject.position;
                for (int i = 0; i < count; i++)
                {
                    job.sourceOffsets[i] = data.maintainOffset
                        ? drivenPos - sourceObjects.GetTransform(i).position
                        : Vector3.zero;
                }

                return job;
            }
            catch
            {
                Destroy(job);
                throw;
            }
        }

        public override void Destroy(MultiPositionConstraintJob job)
        {
            if (job.sourceTransforms.IsCreated) job.sourceTransforms.Dispose();
            if (job.sourceWeights.IsCreated) job.sourceWeights.Dispose();
            if (job.sourceOffsets.IsCreated) job.sourceOffsets.Dispose();
            if (job.weightBuffer.IsCreated) job.weightBuffer.Dispose();
        }
    }
}
