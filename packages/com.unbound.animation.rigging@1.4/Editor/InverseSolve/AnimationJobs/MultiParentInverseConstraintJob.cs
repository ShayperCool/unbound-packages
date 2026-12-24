using Unity.Burst;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    [BurstCompile]
    public struct MultiParentInverseConstraintJob : IWeightedAnimationJob
    {
        public ReadOnlyTransformHandle driven;
        public ReadOnlyTransformHandle drivenParent;
        public NativeArray<ReadWriteTransformHandle> sourceTransforms;
        public NativeArray<PropertyStreamHandle> sourceWeights;
        public NativeArray<AffineTransform> sourceOffsets;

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

            driven.GetGlobalTR(stream, out Vector3 drivenPos, out Quaternion drivenRot);
            var drivenTx = new AffineTransform(drivenPos, drivenRot);

            for (int i = 0; i < count; i++)
            {
                if (sourceWeights[i].GetFloat(stream) > 0f)
                {
                    AffineTransform srcTx = drivenTx * sourceOffsets[i].Inverse();
                    sourceTransforms[i].SetGlobalTR(stream, srcTx.translation, srcTx.rotation);
                }
                else
                {
                    AnimationRuntimeUtils.PassThrough(stream, sourceTransforms[i]);
                }
            }
        }
    }

    public class MultiParentInverseConstraintJobBinder<T> : AnimationJobBinder<MultiParentInverseConstraintJob, T>
        where T : struct, IAnimationJobData, IMultiParentConstraintData
    {
        public override MultiParentInverseConstraintJob Create(Animator animator, ref T data, Component component)
        {
            WeightedTransformArray sourceObjects = data.sourceObjects;
            int count = sourceObjects.Count;

            var job = default(MultiParentInverseConstraintJob);
            try
            {
                job.driven = ReadOnlyTransformHandle.Bind(animator, data.constrainedObject);

                if (data.constrainedObject.parent != null)
                    job.drivenParent = ReadOnlyTransformHandle.Bind(animator, data.constrainedObject.parent);

                job.sourceOffsets = new NativeArray<AffineTransform>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);

                WeightedTransformArrayBinder.BindReadWriteTransforms(animator, component, sourceObjects, out job.sourceTransforms);
                WeightedTransformArrayBinder.BindWeights(animator, component, sourceObjects, data.sourceObjectsProperty, out job.sourceWeights);

                var drivenTx = new AffineTransform(data.constrainedObject.position, data.constrainedObject.rotation);
                for (int i = 0; i < count; i++)
                {
                    Transform src = sourceObjects.GetTransform(i);
                    var srcTx = new AffineTransform(src.position, src.rotation);
                    AffineTransform tmp = srcTx.InverseMul(drivenTx);
                    var offset = AffineTransform.identity;
                    if (data.maintainPositionOffset)
                        offset.translation = tmp.translation;
                    if (data.maintainRotationOffset)
                        offset.rotation = tmp.rotation;
                    job.sourceOffsets[i] = offset;
                }

                return job;
            }
            catch
            {
                Destroy(job);
                throw;
            }
        }

        public override void Destroy(MultiParentInverseConstraintJob job)
        {
            if (job.sourceTransforms.IsCreated) job.sourceTransforms.Dispose();
            if (job.sourceWeights.IsCreated) job.sourceWeights.Dispose();
            if (job.sourceOffsets.IsCreated) job.sourceOffsets.Dispose();
        }
    }
}
