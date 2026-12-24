using Unity.Burst;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    [BurstCompile]
    public struct MultiAimInverseConstraintJob : IWeightedAnimationJob
    {
        public ReadOnlyTransformHandle driven;
        public ReadOnlyTransformHandle drivenParent;
        public Vector3Property drivenOffset;
        public NativeArray<ReadWriteTransformHandle> sourceTransforms;
        public NativeArray<PropertyStreamHandle> sourceWeights;
        public NativeArray<Quaternion> sourceOffsets;
        public NativeArray<float> weightBuffer;
        public Vector3 aimAxis;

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
            driven.GetGlobalTR(stream, out Vector3 drivenPos, out Quaternion drivenRot);
            Vector3 offset = drivenOffset.Get(stream);
            if (offset.sqrMagnitude > 0f)
                drivenRot *= Quaternion.Inverse(Quaternion.Euler(offset));

            Vector3 aimDir = drivenRot * aimAxis;

            for (int i = 0; i < count; i++)
            {
                if (weightBuffer[i] > 0f)
                {
                    Vector3 srcPos = sourceTransforms[i].GetPosition(stream);
                    float dist = Vector3.Distance(drivenPos, srcPos);
                    Vector3 targetDir = Quaternion.Inverse(sourceOffsets[i]) * aimDir;
                    sourceTransforms[i].SetPosition(stream, drivenPos + targetDir.normalized * dist);
                }
                else
                {
                    AnimationRuntimeUtils.PassThrough(stream, sourceTransforms[i]);
                }
            }
        }
    }

    public class MultiAimInverseConstraintJobBinder<T> : AnimationJobBinder<MultiAimInverseConstraintJob, T>
        where T : struct, IAnimationJobData, IMultiAimConstraintData
    {
        public override MultiAimInverseConstraintJob Create(Animator animator, ref T data, Component component)
        {
            WeightedTransformArray sourceObjects = data.sourceObjects;
            int count = sourceObjects.Count;

            var job = default(MultiAimInverseConstraintJob);
            try
            {
                job.driven = ReadOnlyTransformHandle.Bind(animator, data.constrainedObject);
                job.drivenOffset = Vector3Property.Bind(animator, component, data.offsetVector3Property);
                job.aimAxis = data.aimAxis;

                if (data.constrainedObject.parent != null)
                    job.drivenParent = ReadOnlyTransformHandle.Bind(animator, data.constrainedObject.parent);

                job.sourceOffsets = new NativeArray<Quaternion>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                job.weightBuffer = new NativeArray<float>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);

                WeightedTransformArrayBinder.BindReadWriteTransforms(animator, component, sourceObjects, out job.sourceTransforms);
                WeightedTransformArrayBinder.BindWeights(animator, component, sourceObjects, data.sourceObjectsProperty, out job.sourceWeights);

                Vector3 drivenPos = data.constrainedObject.position;
                Vector3 drivenAimDir = data.constrainedObject.rotation * data.aimAxis;
                for (int i = 0; i < count; i++)
                {
                    if (data.maintainOffset)
                    {
                        Vector3 toSrc = sourceObjects.GetTransform(i).position - drivenPos;
                        job.sourceOffsets[i] = toSrc.sqrMagnitude > 1e-8f
                            ? QuaternionExt.FromToRotation(toSrc, drivenAimDir)
                            : Quaternion.identity;
                    }
                    else
                    {
                        job.sourceOffsets[i] = Quaternion.identity;
                    }
                }

                return job;
            }
            catch
            {
                Destroy(job);
                throw;
            }
        }

        public override void Destroy(MultiAimInverseConstraintJob job)
        {
            if (job.sourceTransforms.IsCreated) job.sourceTransforms.Dispose();
            if (job.sourceWeights.IsCreated) job.sourceWeights.Dispose();
            if (job.sourceOffsets.IsCreated) job.sourceOffsets.Dispose();
            if (job.weightBuffer.IsCreated) job.weightBuffer.Dispose();
        }
    }
}
