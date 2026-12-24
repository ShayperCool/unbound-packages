using System;

namespace UnityEngine.Animations.Rigging
{
    public interface IMultiRotationConstraintData
    {
        Transform constrainedObject { get; }
        WeightedTransformArray sourceObjects { get; }
        string sourceObjectsProperty { get; }
        bool constrainedXAxis { get; }
        bool constrainedYAxis { get; }
        bool constrainedZAxis { get; }
        bool maintainOffset { get; }
        string offsetVector3Property { get; }
    }

    [Serializable]
    public struct MultiRotationConstraintData : IAnimationJobData, IMultiRotationConstraintData
    {
        [SerializeField] private Transform m_ConstrainedObject;
        [SyncSceneToStream, SerializeField, WeightRange(0f, 1f)] private WeightedTransformArray m_SourceObjects;
        [SyncSceneToStream, SerializeField] private Vector3 m_Offset;
        [SerializeField] private Vector3Bool m_ConstrainedAxes;
        [SerializeField] private bool m_MaintainOffset;

        public Transform constrainedObject { get => m_ConstrainedObject; set => m_ConstrainedObject = value; }
        public WeightedTransformArray sourceObjects { get => m_SourceObjects; set => m_SourceObjects = value; }
        public Vector3 offset { get => m_Offset; set => m_Offset = value; }
        public bool maintainOffset { get => m_MaintainOffset; set => m_MaintainOffset = value; }

        public bool constrainedXAxis { get => m_ConstrainedAxes.x; set => m_ConstrainedAxes.x = value; }
        public bool constrainedYAxis { get => m_ConstrainedAxes.y; set => m_ConstrainedAxes.y = value; }
        public bool constrainedZAxis { get => m_ConstrainedAxes.z; set => m_ConstrainedAxes.z = value; }

        string IMultiRotationConstraintData.sourceObjectsProperty => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_SourceObjects));
        string IMultiRotationConstraintData.offsetVector3Property => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_Offset));

        bool IAnimationJobData.IsValid()
        {
            if (m_ConstrainedObject == null || m_SourceObjects.Count == 0)
                return false;

            for (int i = 0; i < m_SourceObjects.Count; i++)
            {
                if (m_SourceObjects.GetTransform(i) == null)
                    return false;
            }
            return true;
        }

        void IAnimationJobData.SetDefaultValues()
        {
            m_ConstrainedObject = null;
            m_SourceObjects = new WeightedTransformArray(0);
            m_Offset = Vector3.zero;
            m_ConstrainedAxes = new Vector3Bool(true);
            m_MaintainOffset = false;
        }
    }

    [AddComponentMenu("Animation Rigging/Multi-Rotation Constraint")]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.4/manual/constraints/MultiRotationConstraint.html")]
    public class MultiRotationConstraint : RigConstraint<MultiRotationConstraintJob, MultiRotationConstraintData, MultiRotationConstraintJobBinder<MultiRotationConstraintData>>
    {
        protected override void OnValidate()
        {
            base.OnValidate();
            var weights = m_Data.sourceObjects;
            WeightedTransformArray.OnValidate(ref weights, 0f, 1f);
            m_Data.sourceObjects = weights;
        }
    }
}
