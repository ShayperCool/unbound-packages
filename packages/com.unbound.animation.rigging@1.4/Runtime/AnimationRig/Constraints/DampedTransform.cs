using System;

namespace UnityEngine.Animations.Rigging
{
    public interface IDampedTransformData
    {
        Transform constrainedObject { get; }
        Transform sourceObject { get; }
        string dampPositionFloatProperty { get; }
        string dampRotationFloatProperty { get; }
        bool maintainAim { get; }
    }

    [Serializable]
    public struct DampedTransformData : IAnimationJobData, IDampedTransformData
    {
        [SerializeField] private Transform m_ConstrainedObject;
        [SyncSceneToStream, SerializeField] private Transform m_Source;
        [SyncSceneToStream, SerializeField, Range(0f, 1f)] private float m_DampPosition;
        [SyncSceneToStream, SerializeField, Range(0f, 1f)] private float m_DampRotation;
        [SerializeField] private bool m_MaintainAim;

        public Transform constrainedObject { get => m_ConstrainedObject; set => m_ConstrainedObject = value; }
        public Transform sourceObject { get => m_Source; set => m_Source = value; }
        public float dampPosition { get => m_DampPosition; set => m_DampPosition = Mathf.Clamp01(value); }
        public float dampRotation { get => m_DampRotation; set => m_DampRotation = Mathf.Clamp01(value); }
        public bool maintainAim { get => m_MaintainAim; set => m_MaintainAim = value; }

        string IDampedTransformData.dampPositionFloatProperty => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_DampPosition));
        string IDampedTransformData.dampRotationFloatProperty => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_DampRotation));

        bool IAnimationJobData.IsValid()
        {
            return m_ConstrainedObject != null && m_Source != null;
        }

        void IAnimationJobData.SetDefaultValues()
        {
            m_ConstrainedObject = null;
            m_Source = null;
            m_DampPosition = 0.5f;
            m_DampRotation = 0.5f;
            m_MaintainAim = true;
        }
    }

    [AddComponentMenu("Animation Rigging/Damped Transform")]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.4/manual/constraints/DampedTransform.html")]
    public class DampedTransform : RigConstraint<DampedTransformJob, DampedTransformData, DampedTransformJobBinder<DampedTransformData>>
    {
        protected override void OnValidate()
        {
            base.OnValidate();
            m_Data.dampPosition = Mathf.Clamp01(m_Data.dampPosition);
            m_Data.dampRotation = Mathf.Clamp01(m_Data.dampRotation);
        }
    }
}
