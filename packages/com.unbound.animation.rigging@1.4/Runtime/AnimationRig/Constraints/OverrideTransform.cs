using System;

namespace UnityEngine.Animations.Rigging
{
    public interface IOverrideTransformData
    {
        Transform constrainedObject { get; }
        Transform sourceObject { get; }
        int space { get; }
        string positionVector3Property { get; }
        string rotationVector3Property { get; }
        string positionWeightFloatProperty { get; }
        string rotationWeightFloatProperty { get; }
    }

    [Serializable]
    public struct OverrideTransformData : IAnimationJobData, IOverrideTransformData
    {
        [Serializable]
        public enum Space
        {
            World = 0,
            Local = 1,
            Pivot = 2
        }

        [SerializeField] private Transform m_ConstrainedObject;
        [SyncSceneToStream, SerializeField] private Transform m_OverrideSource;
        [SyncSceneToStream, SerializeField] private Vector3 m_OverridePosition;
        [SyncSceneToStream, SerializeField] private Vector3 m_OverrideRotation;
        [SyncSceneToStream, SerializeField, Range(0f, 1f)] private float m_PositionWeight;
        [SyncSceneToStream, SerializeField, Range(0f, 1f)] private float m_RotationWeight;
        [SerializeField] private Space m_Space;

        public Transform constrainedObject { get => m_ConstrainedObject; set => m_ConstrainedObject = value; }
        public Transform sourceObject { get => m_OverrideSource; set => m_OverrideSource = value; }
        public Vector3 position { get => m_OverridePosition; set => m_OverridePosition = value; }
        public Vector3 rotation { get => m_OverrideRotation; set => m_OverrideRotation = value; }
        public float positionWeight { get => m_PositionWeight; set => m_PositionWeight = Mathf.Clamp01(value); }
        public float rotationWeight { get => m_RotationWeight; set => m_RotationWeight = Mathf.Clamp01(value); }
        public Space space { get => m_Space; set => m_Space = value; }

        int IOverrideTransformData.space => (int)m_Space;
        string IOverrideTransformData.positionVector3Property => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_OverridePosition));
        string IOverrideTransformData.rotationVector3Property => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_OverrideRotation));
        string IOverrideTransformData.positionWeightFloatProperty => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_PositionWeight));
        string IOverrideTransformData.rotationWeightFloatProperty => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_RotationWeight));

        bool IAnimationJobData.IsValid()
        {
            return m_ConstrainedObject != null;
        }

        void IAnimationJobData.SetDefaultValues()
        {
            m_ConstrainedObject = null;
            m_OverrideSource = null;
            m_OverridePosition = Vector3.zero;
            m_OverrideRotation = Vector3.zero;
            m_PositionWeight = 1f;
            m_RotationWeight = 1f;
            m_Space = Space.Pivot;
        }
    }

    [AddComponentMenu("Animation Rigging/Override Transform")]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.4/manual/constraints/OverrideTransform.html")]
    public class OverrideTransform : RigConstraint<OverrideTransformJob, OverrideTransformData, OverrideTransformJobBinder<OverrideTransformData>>
    {
        protected override void OnValidate()
        {
            base.OnValidate();
            m_Data.positionWeight = Mathf.Clamp01(m_Data.positionWeight);
            m_Data.rotationWeight = Mathf.Clamp01(m_Data.rotationWeight);
        }
    }
}
