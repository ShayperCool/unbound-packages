using Unity.Burst;

namespace UnityEngine.Animations.Rigging
{
    [BurstCompile]
    public struct BlendConstraintJob : IWeightedAnimationJob
    {
        public ReadWriteTransformHandle driven;
        public ReadOnlyTransformHandle sourceA;
        public ReadOnlyTransformHandle sourceB;
        public AffineTransform sourceAOffset;
        public AffineTransform sourceBOffset;
        public BoolProperty blendPosition;
        public BoolProperty blendRotation;
        public FloatProperty positionWeight;
        public FloatProperty rotationWeight;

        public FloatProperty jobWeight { get; set; }

        public void ProcessRootMotion(AnimationStream stream)
        {
        }

        public void ProcessAnimation(AnimationStream stream)
        {
            float w = jobWeight.Get(stream);
            if (w <= 0f)
            {
                AnimationRuntimeUtils.PassThrough(stream, driven);
                return;
            }

            if (blendPosition.Get(stream))
            {
                Vector3 srcAPos = sourceA.GetPosition(stream) + sourceAOffset.translation;
                Vector3 srcBPos = sourceB.GetPosition(stream) + sourceBOffset.translation;
                Vector3 blendedPos = Vector3.Lerp(srcAPos, srcBPos, positionWeight.Get(stream));
                driven.SetPosition(stream, Vector3.Lerp(driven.GetPosition(stream), blendedPos, w));
            }
            else
            {
                driven.SetLocalPosition(stream, driven.GetLocalPosition(stream));
            }

            if (blendRotation.Get(stream))
            {
                Quaternion srcARot = sourceA.GetRotation(stream) * sourceAOffset.rotation;
                Quaternion srcBRot = sourceB.GetRotation(stream) * sourceBOffset.rotation;
                Quaternion blendedRot = Quaternion.Lerp(srcARot, srcBRot, rotationWeight.Get(stream));
                driven.SetRotation(stream, Quaternion.Lerp(driven.GetRotation(stream), blendedRot, w));
            }
            else
            {
                driven.SetLocalRotation(stream, driven.GetLocalRotation(stream));
            }
        }
    }

    public class BlendConstraintJobBinder<T> : AnimationJobBinder<BlendConstraintJob, T>
        where T : struct, IAnimationJobData, IBlendConstraintData
    {
        public override BlendConstraintJob Create(Animator animator, ref T data, Component component)
        {
            var offsetA = AffineTransform.identity;
            var offsetB = AffineTransform.identity;

            if (data.maintainPositionOffsets)
            {
                Vector3 drivenPos = data.constrainedObject.position;
                offsetA.translation = drivenPos - data.sourceObjectA.position;
                offsetB.translation = drivenPos - data.sourceObjectB.position;
            }

            if (data.maintainRotationOffsets)
            {
                Quaternion drivenRot = data.constrainedObject.rotation;
                offsetA.rotation = Quaternion.Inverse(data.sourceObjectA.rotation) * drivenRot;
                offsetB.rotation = Quaternion.Inverse(data.sourceObjectB.rotation) * drivenRot;
            }

            return new BlendConstraintJob
            {
                driven = ReadWriteTransformHandle.Bind(animator, data.constrainedObject),
                sourceA = ReadOnlyTransformHandle.Bind(animator, data.sourceObjectA),
                sourceB = ReadOnlyTransformHandle.Bind(animator, data.sourceObjectB),
                sourceAOffset = offsetA,
                sourceBOffset = offsetB,
                blendPosition = BoolProperty.Bind(animator, component, data.blendPositionBoolProperty),
                blendRotation = BoolProperty.Bind(animator, component, data.blendRotationBoolProperty),
                positionWeight = FloatProperty.Bind(animator, component, data.positionWeightFloatProperty),
                rotationWeight = FloatProperty.Bind(animator, component, data.rotationWeightFloatProperty)
            };
        }

        public override void Destroy(BlendConstraintJob job)
        {
        }
    }
}
