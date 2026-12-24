using Unity.Burst;

namespace UnityEngine.Animations.Rigging
{
    [BurstCompile]
    public struct TwoBoneIKConstraintJob : IWeightedAnimationJob
    {
        public ReadWriteTransformHandle root;
        public ReadWriteTransformHandle mid;
        public ReadWriteTransformHandle tip;
        public ReadOnlyTransformHandle hint;
        public ReadOnlyTransformHandle target;
        public AffineTransform targetOffset;
        public FloatProperty targetPositionWeight;
        public FloatProperty targetRotationWeight;
        public FloatProperty hintWeight;

        public FloatProperty jobWeight { get; set; }

        public void ProcessRootMotion(AnimationStream stream)
        {
        }

        public void ProcessAnimation(AnimationStream stream)
        {
            float w = jobWeight.Get(stream);
            if (w > 0f)
            {
                AnimationRuntimeUtils.SolveTwoBoneIK(
                    stream,
                    root,
                    mid,
                    tip,
                    target,
                    hint,
                    targetPositionWeight.Get(stream) * w,
                    targetRotationWeight.Get(stream) * w,
                    hintWeight.Get(stream) * w,
                    targetOffset);
            }
            else
            {
                AnimationRuntimeUtils.PassThrough(stream, root);
                AnimationRuntimeUtils.PassThrough(stream, mid);
                AnimationRuntimeUtils.PassThrough(stream, tip);
            }
        }
    }

    public class TwoBoneIKConstraintJobBinder<T> : AnimationJobBinder<TwoBoneIKConstraintJob, T>
        where T : struct, IAnimationJobData, ITwoBoneIKConstraintData
    {
        public override TwoBoneIKConstraintJob Create(Animator animator, ref T data, Component component)
        {
            var job = new TwoBoneIKConstraintJob
            {
                root = ReadWriteTransformHandle.Bind(animator, data.root),
                mid = ReadWriteTransformHandle.Bind(animator, data.mid),
                tip = ReadWriteTransformHandle.Bind(animator, data.tip),
                target = ReadOnlyTransformHandle.Bind(animator, data.target),
                targetOffset = AffineTransform.identity,
                targetPositionWeight = FloatProperty.Bind(animator, component, data.targetPositionWeightFloatProperty),
                targetRotationWeight = FloatProperty.Bind(animator, component, data.targetRotationWeightFloatProperty),
                hintWeight = FloatProperty.Bind(animator, component, data.hintWeightFloatProperty)
            };

            if (data.hint != null)
                job.hint = ReadOnlyTransformHandle.Bind(animator, data.hint);

            if (data.maintainTargetPositionOffset)
                job.targetOffset.translation = data.tip.position - data.target.position;
            if (data.maintainTargetRotationOffset)
                job.targetOffset.rotation = Quaternion.Inverse(data.target.rotation) * data.tip.rotation;

            return job;
        }

        public override void Destroy(TwoBoneIKConstraintJob job)
        {
        }
    }
}
