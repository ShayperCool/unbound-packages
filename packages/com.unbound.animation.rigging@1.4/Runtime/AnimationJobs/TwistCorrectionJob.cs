using Unity.Burst;
using Unity.Collections;

namespace UnityEngine.Animations.Rigging
{
    [BurstCompile]
    public struct TwistCorrectionJob : IWeightedAnimationJob
    {
        public ReadOnlyTransformHandle source;
        public Quaternion sourceInverseBindRotation;
        public Vector3 axisMask;
        public NativeArray<ReadWriteTransformHandle> twistTransforms;
        public NativeArray<Quaternion> twistBindRotations;
        public NativeArray<PropertyStreamHandle> twistWeights;
        public NativeArray<float> weightBuffer;

        public FloatProperty jobWeight { get; set; }

        public void ProcessRootMotion(AnimationStream stream)
        {
        }

        public void ProcessAnimation(AnimationStream stream)
        {
            float w = jobWeight.Get(stream);
            int count = twistTransforms.Length;
            if (w > 0f && count > 0)
            {
                Quaternion qDelta = sourceInverseBindRotation * source.GetLocalRotation(stream);
                Quaternion twistRot = QuaternionExt.NormalizeSafe(new Quaternion(
                    axisMask.x * qDelta.x,
                    axisMask.y * qDelta.y,
                    axisMask.z * qDelta.z,
                    qDelta.w));
                Quaternion invTwistRot = Quaternion.Inverse(twistRot);

                AnimationStreamHandleUtility.ReadFloats(stream, twistWeights, weightBuffer);

                for (int i = 0; i < count; i++)
                {
                    float tw = Mathf.Clamp(weightBuffer[i], -1f, 1f);
                    Quaternion rot = Quaternion.Lerp(
                        Quaternion.identity,
                        Mathf.Sign(tw) < 0f ? invTwistRot : twistRot,
                        Mathf.Abs(tw));
                    twistTransforms[i].SetLocalRotation(stream, Quaternion.Lerp(twistBindRotations[i], twistBindRotations[i] * rot, w));
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                    AnimationRuntimeUtils.PassThrough(stream, twistTransforms[i]);
            }
        }
    }

    public class TwistCorrectionJobBinder<T> : AnimationJobBinder<TwistCorrectionJob, T>
        where T : struct, IAnimationJobData, ITwistCorrectionData
    {
        public override TwistCorrectionJob Create(Animator animator, ref T data, Component component)
        {
            WeightedTransformArray twistNodes = data.twistNodes;
            int count = twistNodes.Count;

            var job = default(TwistCorrectionJob);
            try
            {
                job.source = ReadOnlyTransformHandle.Bind(animator, data.source);
                job.sourceInverseBindRotation = Quaternion.Inverse(data.source.localRotation);
                job.axisMask = data.twistAxis;
                job.twistBindRotations = new NativeArray<Quaternion>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                job.weightBuffer = new NativeArray<float>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);

                WeightedTransformArrayBinder.BindReadWriteTransforms(animator, component, twistNodes, out job.twistTransforms);
                WeightedTransformArrayBinder.BindWeights(animator, component, twistNodes, data.twistNodesProperty, out job.twistWeights);

                for (int i = 0; i < count; i++)
                    job.twistBindRotations[i] = twistNodes.GetTransform(i).localRotation;

                return job;
            }
            catch
            {
                Destroy(job);
                throw;
            }
        }

        public override void Destroy(TwistCorrectionJob job)
        {
            if (job.twistTransforms.IsCreated) job.twistTransforms.Dispose();
            if (job.twistBindRotations.IsCreated) job.twistBindRotations.Dispose();
            if (job.twistWeights.IsCreated) job.twistWeights.Dispose();
            if (job.weightBuffer.IsCreated) job.weightBuffer.Dispose();
        }
    }
}
