using System;

namespace UnityEngine.Animations.Rigging
{
    public interface IBlendConstraintData
    {
        Transform constrainedObject { get; }
        Transform sourceObjectA { get; }
        Transform sourceObjectB { get; }
        bool maintainPositionOffsets { get; }
        bool maintainRotationOffsets { get; }
        string blendPositionBoolProperty { get; }
        string blendRotationBoolProperty { get; }
        string positionWeightFloatProperty { get; }
        string rotationWeightFloatProperty { get; }
    }

    [Serializable]
    public struct BlendConstraintData : IAnimationJobData, IBlendConstraintData
    {
        [SerializeField] private Transform m_ConstrainedObject;
        [SyncSceneToStream, SerializeField] private Transform m_SourceA;
        [SyncSceneToStream, SerializeField] private Transform m_SourceB;

        [SyncSceneToStream, SerializeField] private bool m_BlendPosition;
        [SyncSceneToStream, SerializeField] private bool m_BlendRotation;
        [SyncSceneToStream, SerializeField, Range(0f, 1f)] private float m_PositionWeight;
        [SyncSceneToStream, SerializeField, Range(0f, 1f)] private float m_RotationWeight;

        [SerializeField] private bool m_MaintainPositionOffsets;
        [SerializeField] private bool m_MaintainRotationOffsets;

        public Transform constrainedObject { get => m_ConstrainedObject; set => m_ConstrainedObject = value; }
        public Transform sourceObjectA { get => m_SourceA; set => m_SourceA = value; }
        public Transform sourceObjectB { get => m_SourceB; set => m_SourceB = value; }

        public bool blendPosition { get => m_BlendPosition; set => m_BlendPosition = value; }
        public bool blendRotation { get => m_BlendRotation; set => m_BlendRotation = value; }
        public float positionWeight { get => m_PositionWeight; set => m_PositionWeight = Mathf.Clamp01(value); }
        public float rotationWeight { get => m_RotationWeight; set => m_RotationWeight = Mathf.Clamp01(value); }
        public bool maintainPositionOffsets { get => m_MaintainPositionOffsets; set => m_MaintainPositionOffsets = value; }
        public bool maintainRotationOffsets { get => m_MaintainRotationOffsets; set => m_MaintainRotationOffsets = value; }

        string IBlendConstraintData.blendPositionBoolProperty => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_BlendPosition));
        string IBlendConstraintData.blendRotationBoolProperty => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_BlendRotation));
        string IBlendConstraintData.positionWeightFloatProperty => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_PositionWeight));
        string IBlendConstraintData.rotationWeightFloatProperty => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_RotationWeight));

        bool IAnimationJobData.IsValid()
        {
            return m_ConstrainedObject != null && m_SourceA != null && m_SourceB != null;
        }

        void IAnimationJobData.SetDefaultValues()
        {
            m_ConstrainedObject = null;
            m_SourceA = null;
            m_SourceB = null;
            m_BlendPosition = true;
            m_BlendRotation = true;
            m_PositionWeight = 0.5f;
            m_RotationWeight = 0.5f;
            m_MaintainPositionOffsets = false;
            m_MaintainRotationOffsets = false;
        }
    }

    [AddComponentMenu("Animation Rigging/Blend Constraint")]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.4/manual/constraints/BlendConstraint.html")]
    public class BlendConstraint : RigConstraint<BlendConstraintJob, BlendConstraintData, BlendConstraintJobBinder<BlendConstraintData>>
    {
        protected override void OnValidate()
        {
            base.OnValidate();
            m_Data.positionWeight = Mathf.Clamp01(m_Data.positionWeight);
            m_Data.rotationWeight = Mathf.Clamp01(m_Data.rotationWeight);
        }
    }
}
