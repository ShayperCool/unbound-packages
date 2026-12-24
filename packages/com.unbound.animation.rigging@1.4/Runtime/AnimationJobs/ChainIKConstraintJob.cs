using Unity.Burst;
using Unity.Collections;

namespace UnityEngine.Animations.Rigging
{
    [BurstCompile]
    public struct ChainIKConstraintJob : IWeightedAnimationJob
    {
        public NativeArray<ReadWriteTransformHandle> chain;
        public ReadOnlyTransformHandle target;
        public AffineTransform targetOffset;
        public NativeArray<float> linkLengths;
        public NativeArray<Vector3> linkPositions;
        public FloatProperty chainRotationWeight;
        public FloatProperty tipRotationWeight;
        public float maxReach;
        public AnimationJobCache cache;
        public CacheIndex maxIterationsIdx;
        public CacheIndex toleranceIdx;

        public FloatProperty jobWeight { get; set; }

        public void ProcessRootMotion(AnimationStream stream)
        {
        }

        public void ProcessAnimation(AnimationStream stream)
        {
            float w = jobWeight.Get(stream);
            int count = chain.Length;
            if (w > 0f && count > 2)
            {
                for (int i = 0; i < count; i++)
                    linkPositions[i] = chain[i].GetPosition(stream);

                target.GetGlobalTR(stream, out Vector3 targetPos, out Quaternion targetRot);
                Vector3 goalPos = targetPos + targetOffset.translation;

                int maxIter = (int)cache.GetRaw(maxIterationsIdx);
                float tol = cache.GetRaw(toleranceIdx);

                if (AnimationRuntimeUtils.SolveFABRIK(ref linkPositions, ref linkLengths, goalPos, tol, maxReach, maxIter))
                {
                    float chainW = chainRotationWeight.Get(stream) * w;
                    for (int i = 0; i < count - 1; i++)
                    {
                        Vector3 prevDir = chain[i + 1].GetPosition(stream) - chain[i].GetPosition(stream);
                        Vector3 newDir = linkPositions[i + 1] - linkPositions[i];
                        Quaternion rot = chain[i].GetRotation(stream);
                        Quaternion deltaRot = QuaternionExt.FromToRotation(prevDir, newDir);
                        chain[i].SetRotation(stream, Quaternion.Lerp(rot, deltaRot * rot, chainW));
                    }
                }

                int tipIdx = count - 1;
                float tipW = tipRotationWeight.Get(stream) * w;
                chain[tipIdx].SetRotation(stream, Quaternion.Lerp(chain[tipIdx].GetRotation(stream), targetRot * targetOffset.rotation, tipW));
            }
            else
            {
                for (int i = 0; i < count; i++)
                    AnimationRuntimeUtils.PassThrough(stream, chain[i]);
            }
        }
    }

    public class ChainIKConstraintJobBinder<T> : AnimationJobBinder<ChainIKConstraintJob, T>
        where T : struct, IAnimationJobData, IChainIKConstraintData
    {
        public override ChainIKConstraintJob Create(Animator animator, ref T data, Component component)
        {
            Transform[] chainTransforms = ConstraintsUtils.ExtractChain(data.root, data.tip);
            int count = chainTransforms.Length;

            var job = default(ChainIKConstraintJob);
            try
            {
                job.target = ReadOnlyTransformHandle.Bind(animator, data.target);
                job.targetOffset = AffineTransform.identity;
                job.chainRotationWeight = FloatProperty.Bind(animator, component, data.chainRotationWeightFloatProperty);
                job.tipRotationWeight = FloatProperty.Bind(animator, component, data.tipRotationWeightFloatProperty);
                job.maxReach = 0f;
                job.chain = new NativeArray<ReadWriteTransformHandle>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                job.linkPositions = new NativeArray<Vector3>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                job.linkLengths = new NativeArray<float>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);

                for (int i = 0; i < count; i++)
                {
                    job.chain[i] = ReadWriteTransformHandle.Bind(animator, chainTransforms[i]);
                    if (i < count - 1)
                    {
                        float len = Vector3.Distance(chainTransforms[i].position, chainTransforms[i + 1].position);
                        job.linkLengths[i] = len;
                        job.maxReach += len;
                    }
                    else
                    {
                        job.linkLengths[i] = 0f;
                    }
                }

                if (data.maintainTargetPositionOffset)
                    job.targetOffset.translation = data.tip.position - data.target.position;
                if (data.maintainTargetRotationOffset)
                    job.targetOffset.rotation = Quaternion.Inverse(data.target.rotation) * data.tip.rotation;

                var cacheBuilder = new AnimationJobCacheBuilder();
                job.maxIterationsIdx = cacheBuilder.Add(data.maxIterations);
                job.toleranceIdx = cacheBuilder.Add(data.tolerance);
                job.cache = cacheBuilder.Build();

                return job;
            }
            catch
            {
                Destroy(job);
                throw;
            }
        }

        public override void Destroy(ChainIKConstraintJob job)
        {
            if (job.chain.IsCreated) job.chain.Dispose();
            if (job.linkPositions.IsCreated) job.linkPositions.Dispose();
            if (job.linkLengths.IsCreated) job.linkLengths.Dispose();
            job.cache.Dispose();
        }

        public override void Update(ChainIKConstraintJob job, ref T data)
        {
            job.cache.SetRaw(data.maxIterations, job.maxIterationsIdx);
            job.cache.SetRaw(data.tolerance, job.toleranceIdx);
        }
    }
}
