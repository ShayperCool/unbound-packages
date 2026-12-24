using Unity.Burst;
using Unity.Collections;

namespace UnityEngine.Animations.Rigging
{
    [BurstCompile]
    public struct TwistChainConstraintJob : IWeightedAnimationJob
    {
        public ReadWriteTransformHandle rootTarget;
        public ReadWriteTransformHandle tipTarget;
        public NativeArray<ReadWriteTransformHandle> chain;
        public NativeArray<float> steps;
        public NativeArray<float> weights;
        public NativeArray<Quaternion> rotations;

        public FloatProperty jobWeight { get; set; }

        public void ProcessRootMotion(AnimationStream stream)
        {
        }

        public void ProcessAnimation(AnimationStream stream)
        {
            float w = jobWeight.Get(stream);
            int count = chain.Length;
            if (w > 0f && count > 0)
            {
                Quaternion rootRot = rootTarget.GetRotation(stream);
                Quaternion tipRot = tipTarget.GetRotation(stream);

                chain[0].SetRotation(stream, Quaternion.Lerp(chain[0].GetRotation(stream), rootRot, w));

                for (int i = 1; i < count - 1; i++)
                {
                    Quaternion targetRot = Quaternion.Lerp(rootRot, tipRot, weights[i]) * rotations[i];
                    chain[i].SetRotation(stream, Quaternion.Lerp(chain[i].GetRotation(stream), targetRot, w));
                }

                if (count > 1)
                    chain[count - 1].SetRotation(stream, Quaternion.Lerp(chain[count - 1].GetRotation(stream), tipRot, w));

#if UNITY_EDITOR
                rootTarget.SetPosition(stream, chain[0].GetPosition(stream));
                tipTarget.SetPosition(stream, chain[count - 1].GetPosition(stream));
#endif
            }
            else
            {
                for (int i = 0; i < count; i++)
                    AnimationRuntimeUtils.PassThrough(stream, chain[i]);
            }
        }
    }

    public class TwistChainConstraintJobBinder<T> : AnimationJobBinder<TwistChainConstraintJob, T>
        where T : struct, IAnimationJobData, ITwistChainConstraintData
    {
        public override TwistChainConstraintJob Create(Animator animator, ref T data, Component component)
        {
            Transform[] chainTransforms = ConstraintsUtils.ExtractChain(data.root, data.tip);
            float[] extractedSteps = ConstraintsUtils.ExtractSteps(chainTransforms);
            int count = chainTransforms.Length;

            var job = default(TwistChainConstraintJob);
            try
            {
                job.rootTarget = ReadWriteTransformHandle.Bind(animator, data.rootTarget);
                job.tipTarget = ReadWriteTransformHandle.Bind(animator, data.tipTarget);
                job.chain = new NativeArray<ReadWriteTransformHandle>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                job.steps = new NativeArray<float>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                job.weights = new NativeArray<float>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                job.rotations = new NativeArray<Quaternion>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);

                Quaternion rootBindRot = count > 0 ? chainTransforms[0].rotation : Quaternion.identity;
                Quaternion tipBindRot = count > 0 ? chainTransforms[count - 1].rotation : Quaternion.identity;

                for (int i = 0; i < count; i++)
                {
                    job.chain[i] = ReadWriteTransformHandle.Bind(animator, chainTransforms[i]);
                    job.steps[i] = extractedSteps[i];
                    float weight = data.curve != null ? Mathf.Clamp01(data.curve.Evaluate(extractedSteps[i])) : extractedSteps[i];
                    job.weights[i] = weight;

                    if (i == 0 || i == count - 1)
                    {
                        job.rotations[i] = Quaternion.identity;
                    }
                    else
                    {
                        Quaternion interp = Quaternion.Lerp(rootBindRot, tipBindRot, weight);
                        job.rotations[i] = Quaternion.Inverse(interp) * chainTransforms[i].rotation;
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

        public override void Update(TwistChainConstraintJob job, ref T data)
        {
#if UNITY_EDITOR
            if (data.curve == null || !job.weights.IsCreated || !job.steps.IsCreated)
                return;

            int count = job.weights.Length;
            for (int i = 0; i < count; i++)
                job.weights[i] = Mathf.Clamp01(data.curve.Evaluate(job.steps[i]));
#endif
        }

        public override void Destroy(TwistChainConstraintJob job)
        {
            if (job.chain.IsCreated) job.chain.Dispose();
            if (job.steps.IsCreated) job.steps.Dispose();
            if (job.weights.IsCreated) job.weights.Dispose();
            if (job.rotations.IsCreated) job.rotations.Dispose();
        }
    }
}
