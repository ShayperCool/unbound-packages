using Unity.Burst;
using Unity.Collections;

namespace UnityEngine.Animations.Rigging
{
    [BurstCompile]
    public struct MultiRotationConstraintJob : IWeightedAnimationJob
    {
        private const float k_MinWeight = 1e-5f;

        public ReadWriteTransformHandle driven;
        public ReadOnlyTransformHandle drivenParent;
        public Vector3Property drivenOffset;
        public NativeArray<ReadOnlyTransformHandle> sourceTransforms;
        public NativeArray<PropertyStreamHandle> sourceWeights;
        public NativeArray<Quaternion> sourceOffsets;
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
            Quaternion accumRot = QuaternionExt.zero;
            float accumWeights = 0f;
            int count = sourceTransforms.Length;

            for (int i = 0; i < count; i++)
            {
                float nw = weightBuffer[i] * weightScale;
                if (nw < k_MinWeight)
                    continue;

                Quaternion srcRot = sourceTransforms[i].GetRotation(stream) * sourceOffsets[i];
                accumRot = QuaternionExt.Add(accumRot, QuaternionExt.Scale(srcRot, nw));
                accumWeights += nw;
            }

            if (accumWeights < k_MinWeight)
            {
                AnimationRuntimeUtils.PassThrough(stream, driven);
                return;
            }

            accumRot = QuaternionExt.NormalizeSafe(accumRot);
            if (accumWeights < 1f)
                accumRot = Quaternion.Lerp(driven.GetRotation(stream), accumRot, accumWeights);

            if (drivenParent.IsValid(stream))
                accumRot = Quaternion.Inverse(drivenParent.GetRotation(stream)) * accumRot;

            Quaternion currentLRot = driven.GetLocalRotation(stream);
            if (Vector3.Dot(axesMask, axesMask) < 3f)
                accumRot = Quaternion.Euler(AnimationRuntimeUtils.Lerp(currentLRot.eulerAngles, accumRot.eulerAngles, axesMask));

            Vector3 offsetEuler = drivenOffset.Get(stream);
            if (offsetEuler.sqrMagnitude > 0f)
                accumRot *= Quaternion.Euler(offsetEuler);

            driven.SetLocalRotation(stream, Quaternion.Lerp(currentLRot, accumRot, w));
        }
    }

    public class MultiRotationConstraintJobBinder<T> : AnimationJobBinder<MultiRotationConstraintJob, T>
        where T : struct, IAnimationJobData, IMultiRotationConstraintData
    {
        public override MultiRotationConstraintJob Create(Animator animator, ref T data, Component component)
        {
            WeightedTransformArray sourceObjects = data.sourceObjects;
            int count = sourceObjects.Count;

            var job = default(MultiRotationConstraintJob);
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

                job.sourceOffsets = new NativeArray<Quaternion>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                job.weightBuffer = new NativeArray<float>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);

                WeightedTransformArrayBinder.BindReadOnlyTransforms(animator, component, sourceObjects, out job.sourceTransforms);
                WeightedTransformArrayBinder.BindWeights(animator, component, sourceObjects, data.sourceObjectsProperty, out job.sourceWeights);

                Quaternion drivenRot = data.constrainedObject.rotation;
                for (int i = 0; i < count; i++)
                {
                    job.sourceOffsets[i] = data.maintainOffset
                        ? Quaternion.Inverse(sourceObjects.GetTransform(i).rotation) * drivenRot
                        : Quaternion.identity;
                }

                return job;
            }
            catch
            {
                Destroy(job);
                throw;
            }
        }

        public override void Destroy(MultiRotationConstraintJob job)
        {
            if (job.sourceTransforms.IsCreated) job.sourceTransforms.Dispose();
            if (job.sourceWeights.IsCreated) job.sourceWeights.Dispose();
            if (job.sourceOffsets.IsCreated) job.sourceOffsets.Dispose();
            if (job.weightBuffer.IsCreated) job.weightBuffer.Dispose();
        }
    }
}
