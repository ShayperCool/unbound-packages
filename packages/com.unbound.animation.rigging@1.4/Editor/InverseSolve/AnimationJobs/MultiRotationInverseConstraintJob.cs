using Unity.Burst;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    [BurstCompile]
    public struct MultiRotationInverseConstraintJob : IWeightedAnimationJob
    {
        public ReadOnlyTransformHandle driven;
        public ReadOnlyTransformHandle drivenParent;
        public Vector3Property drivenOffset;
        public NativeArray<ReadWriteTransformHandle> sourceTransforms;
        public NativeArray<PropertyStreamHandle> sourceWeights;
        public NativeArray<Quaternion> sourceOffsets;
        public NativeArray<float> weightBuffer;

        public FloatProperty jobWeight { get; set; }

        public void ProcessRootMotion(AnimationStream stream)
        {
        }

        public void ProcessAnimation(AnimationStream stream)
        {
            float w = jobWeight.Get(stream);
            int count = sourceTransforms.Length;
            if (w <= 0f || count == 0)
            {
                for (int i = 0; i < count; i++)
                    AnimationRuntimeUtils.PassThrough(stream, sourceTransforms[i]);
                return;
            }

            AnimationStreamHandleUtility.ReadFloats(stream, sourceWeights, weightBuffer);
            Quaternion drivenRot = driven.GetRotation(stream);
            Vector3 offset = drivenOffset.Get(stream);
            if (offset.sqrMagnitude > 0f)
                drivenRot *= Quaternion.Inverse(Quaternion.Euler(offset));

            for (int i = 0; i < count; i++)
            {
                if (weightBuffer[i] > 0f)
                    sourceTransforms[i].SetRotation(stream, drivenRot * Quaternion.Inverse(sourceOffsets[i]));
                else
                    AnimationRuntimeUtils.PassThrough(stream, sourceTransforms[i]);
            }
        }
    }

    public class MultiRotationInverseConstraintJobBinder<T> : AnimationJobBinder<MultiRotationInverseConstraintJob, T>
        where T : struct, IAnimationJobData, IMultiRotationConstraintData
    {
        public override MultiRotationInverseConstraintJob Create(Animator animator, ref T data, Component component)
        {
            WeightedTransformArray sourceObjects = data.sourceObjects;
            int count = sourceObjects.Count;

            var job = default(MultiRotationInverseConstraintJob);
            try
            {
                job.driven = ReadOnlyTransformHandle.Bind(animator, data.constrainedObject);
                job.drivenOffset = Vector3Property.Bind(animator, component, data.offsetVector3Property);

                if (data.constrainedObject.parent != null)
                    job.drivenParent = ReadOnlyTransformHandle.Bind(animator, data.constrainedObject.parent);

                job.sourceOffsets = new NativeArray<Quaternion>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                job.weightBuffer = new NativeArray<float>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);

                WeightedTransformArrayBinder.BindReadWriteTransforms(animator, component, sourceObjects, out job.sourceTransforms);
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

        public override void Destroy(MultiRotationInverseConstraintJob job)
        {
            if (job.sourceTransforms.IsCreated) job.sourceTransforms.Dispose();
            if (job.sourceWeights.IsCreated) job.sourceWeights.Dispose();
            if (job.sourceOffsets.IsCreated) job.sourceOffsets.Dispose();
            if (job.weightBuffer.IsCreated) job.weightBuffer.Dispose();
        }
    }
}
