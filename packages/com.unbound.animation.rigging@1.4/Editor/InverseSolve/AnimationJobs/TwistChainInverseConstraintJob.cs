using Unity.Burst;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    [BurstCompile]
    public struct TwistChainInverseConstraintJob : IWeightedAnimationJob
    {
        public ReadOnlyTransformHandle root;
        public ReadOnlyTransformHandle tip;
        public ReadWriteTransformHandle rootTarget;
        public ReadWriteTransformHandle tipTarget;

        public FloatProperty jobWeight { get; set; }

        public void ProcessRootMotion(AnimationStream stream)
        {
        }

        public void ProcessAnimation(AnimationStream stream)
        {
            float w = jobWeight.Get(stream);
            if (w > 0f)
            {
                root.GetGlobalTR(stream, out Vector3 rootPos, out Quaternion rootRot);
                tip.GetGlobalTR(stream, out Vector3 tipPos, out Quaternion tipRot);
                rootTarget.SetGlobalTR(stream, rootPos, rootRot);
                tipTarget.SetGlobalTR(stream, tipPos, tipRot);
            }
            else
            {
                AnimationRuntimeUtils.PassThrough(stream, rootTarget);
                AnimationRuntimeUtils.PassThrough(stream, tipTarget);
            }
        }
    }

    public class TwistChainInverseConstraintJobBinder<T> : AnimationJobBinder<TwistChainInverseConstraintJob, T>
        where T : struct, IAnimationJobData, ITwistChainConstraintData
    {
        public override TwistChainInverseConstraintJob Create(Animator animator, ref T data, Component component)
        {
            return new TwistChainInverseConstraintJob
            {
                root = ReadOnlyTransformHandle.Bind(animator, data.root),
                tip = ReadOnlyTransformHandle.Bind(animator, data.tip),
                rootTarget = ReadWriteTransformHandle.Bind(animator, data.rootTarget),
                tipTarget = ReadWriteTransformHandle.Bind(animator, data.tipTarget)
            };
        }

        public override void Destroy(TwistChainInverseConstraintJob job)
        {
        }
    }
}
