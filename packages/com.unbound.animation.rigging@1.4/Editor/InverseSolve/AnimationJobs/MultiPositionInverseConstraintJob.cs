using Unity.Burst;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    [BurstCompile]
    public struct MultiPositionInverseConstraintJob : IWeightedAnimationJob
    {
        public ReadOnlyTransformHandle driven;
        public ReadOnlyTransformHandle drivenParent;
        public Vector3Property drivenOffset;
        public NativeArray<ReadWriteTransformHandle> sourceTransforms;
        public NativeArray<PropertyStreamHandle> sourceWeights;
        public NativeArray<Vector3> sourceOffsets;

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

            Vector3 drivenPos = driven.GetPosition(stream);
            Vector3 offset = drivenOffset.Get(stream);
            if (drivenParent.IsValid(stream))
            {
                drivenParent.GetGlobalTR(stream, out Vector3 pPos, out Quaternion pRot);
                var parentTx = new AffineTransform(pPos, pRot);
                drivenPos = parentTx.Transform(parentTx.InverseTransform(drivenPos) - offset);
            }
            else
            {
                drivenPos -= offset;
            }

            for (int i = 0; i < count; i++)
            {
                if (sourceWeights[i].GetFloat(stream) > 0f)
                    sourceTransforms[i].SetPosition(stream, drivenPos - sourceOffsets[i]);
                else
                    AnimationRuntimeUtils.PassThrough(stream, sourceTransforms[i]);
            }
        }
    }

    public class MultiPositionInverseConstraintJobBinder<T> : AnimationJobBinder<MultiPositionInverseConstraintJob, T>
        where T : struct, IAnimationJobData, IMultiPositionConstraintData
    {
        public override MultiPositionInverseConstraintJob Create(Animator animator, ref T data, Component component)
        {
            WeightedTransformArray sourceObjects = data.sourceObjects;
            int count = sourceObjects.Count;

            var job = default(MultiPositionInverseConstraintJob);
            try
            {
                job.driven = ReadOnlyTransformHandle.Bind(animator, data.constrainedObject);
                job.drivenOffset = Vector3Property.Bind(animator, component, data.offsetVector3Property);

                if (data.constrainedObject.parent != null)
                    job.drivenParent = ReadOnlyTransformHandle.Bind(animator, data.constrainedObject.parent);

                job.sourceOffsets = new NativeArray<Vector3>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);

                WeightedTransformArrayBinder.BindReadWriteTransforms(animator, component, sourceObjects, out job.sourceTransforms);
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

        public override void Destroy(MultiPositionInverseConstraintJob job)
        {
            if (job.sourceTransforms.IsCreated) job.sourceTransforms.Dispose();
            if (job.sourceWeights.IsCreated) job.sourceWeights.Dispose();
            if (job.sourceOffsets.IsCreated) job.sourceOffsets.Dispose();
        }
    }
}
