using Unity.Burst;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    [BurstCompile]
    public struct MultiReferentialInverseConstraintJob : IWeightedAnimationJob
    {
        public NativeArray<ReadWriteTransformHandle> sources;
        public NativeArray<AffineTransform> offsetTx;

        public FloatProperty jobWeight { get; set; }

        public void ProcessRootMotion(AnimationStream stream)
        {
        }

        public void ProcessAnimation(AnimationStream stream)
        {
            int count = sources.Length;
            for (int i = 0; i < count; i++)
                AnimationRuntimeUtils.PassThrough(stream, sources[i]);
        }
    }

    public class MultiReferentialInverseConstraintJobBinder<T> : AnimationJobBinder<MultiReferentialInverseConstraintJob, T>
        where T : struct, IAnimationJobData, IMultiReferentialConstraintData
    {
        public override MultiReferentialInverseConstraintJob Create(Animator animator, ref T data, Component component)
        {
            Transform[] sourceObjs = data.sourceObjects;
            int count = sourceObjs.Length;

            var job = default(MultiReferentialInverseConstraintJob);
            try
            {
                job.sources = new NativeArray<ReadWriteTransformHandle>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                job.offsetTx = new NativeArray<AffineTransform>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);

                for (int i = 0; i < count; i++)
                {
                    job.sources[i] = ReadWriteTransformHandle.Bind(animator, sourceObjs[i]);
                    job.offsetTx[i] = new AffineTransform(sourceObjs[i].position, sourceObjs[i].rotation);
                }

                return job;
            }
            catch
            {
                Destroy(job);
                throw;
            }
        }

        public override void Destroy(MultiReferentialInverseConstraintJob job)
        {
            if (job.sources.IsCreated) job.sources.Dispose();
            if (job.offsetTx.IsCreated) job.offsetTx.Dispose();
        }
    }
}
