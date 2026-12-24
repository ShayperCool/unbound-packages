using Unity.Burst;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    [BurstCompile]
    public struct TwoBoneIKInverseConstraintJob : IWeightedAnimationJob
    {
        public ReadOnlyTransformHandle root;
        public ReadOnlyTransformHandle mid;
        public ReadOnlyTransformHandle tip;
        public ReadWriteTransformHandle target;
        public ReadWriteTransformHandle hint;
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
                AnimationRuntimeUtils.InverseSolveTwoBoneIK(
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
                AnimationRuntimeUtils.PassThrough(stream, target);
                if (hint.IsValid(stream))
                    AnimationRuntimeUtils.PassThrough(stream, hint);
            }
        }
    }

    public class TwoBoneIKInverseConstraintJobBinder<T> : AnimationJobBinder<TwoBoneIKInverseConstraintJob, T>
        where T : struct, IAnimationJobData, ITwoBoneIKConstraintData
    {
        public override TwoBoneIKInverseConstraintJob Create(Animator animator, ref T data, Component component)
        {
            var job = new TwoBoneIKInverseConstraintJob
            {
                root = ReadOnlyTransformHandle.Bind(animator, data.root),
                mid = ReadOnlyTransformHandle.Bind(animator, data.mid),
                tip = ReadOnlyTransformHandle.Bind(animator, data.tip),
                target = ReadWriteTransformHandle.Bind(animator, data.target),
                targetOffset = AffineTransform.identity,
                targetPositionWeight = FloatProperty.Bind(animator, component, data.targetPositionWeightFloatProperty),
                targetRotationWeight = FloatProperty.Bind(animator, component, data.targetRotationWeightFloatProperty),
                hintWeight = FloatProperty.Bind(animator, component, data.hintWeightFloatProperty)
            };

            if (data.hint != null)
                job.hint = ReadWriteTransformHandle.Bind(animator, data.hint);

            if (data.maintainTargetPositionOffset)
                job.targetOffset.translation = data.target.position - data.tip.position;
            if (data.maintainTargetRotationOffset)
                job.targetOffset.rotation = Quaternion.Inverse(data.tip.rotation) * data.target.rotation;

            return job;
        }

        public override void Destroy(TwoBoneIKInverseConstraintJob job)
        {
        }
    }
}
