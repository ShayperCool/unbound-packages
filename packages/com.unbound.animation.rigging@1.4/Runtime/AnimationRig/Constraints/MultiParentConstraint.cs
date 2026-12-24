using System;

namespace UnityEngine.Animations.Rigging
{
    public interface IMultiParentConstraintData
    {
        Transform constrainedObject { get; }
        WeightedTransformArray sourceObjects { get; }
        string sourceObjectsProperty { get; }
        bool constrainedPositionXAxis { get; }
        bool constrainedPositionYAxis { get; }
        bool constrainedPositionZAxis { get; }
        bool constrainedRotationXAxis { get; }
        bool constrainedRotationYAxis { get; }
        bool constrainedRotationZAxis { get; }
        bool maintainPositionOffset { get; }
        bool maintainRotationOffset { get; }
    }

    [Serializable]
    public struct MultiParentConstraintData : IAnimationJobData, IMultiParentConstraintData
    {
        [SerializeField] private Transform m_ConstrainedObject;
        [SyncSceneToStream, SerializeField, WeightRange(0f, 1f)] private WeightedTransformArray m_SourceObjects;

        [SerializeField] private Vector3Bool m_ConstrainedPositionAxes;
        [SerializeField] private Vector3Bool m_ConstrainedRotationAxes;

        [SerializeField] private bool m_MaintainPositionOffset;
        [SerializeField] private bool m_MaintainRotationOffset;

        public Transform constrainedObject { get => m_ConstrainedObject; set => m_ConstrainedObject = value; }
        public WeightedTransformArray sourceObjects { get => m_SourceObjects; set => m_SourceObjects = value; }

        public bool constrainedPositionXAxis { get => m_ConstrainedPositionAxes.x; set => m_ConstrainedPositionAxes.x = value; }
        public bool constrainedPositionYAxis { get => m_ConstrainedPositionAxes.y; set => m_ConstrainedPositionAxes.y = value; }
        public bool constrainedPositionZAxis { get => m_ConstrainedPositionAxes.z; set => m_ConstrainedPositionAxes.z = value; }

        public bool constrainedRotationXAxis { get => m_ConstrainedRotationAxes.x; set => m_ConstrainedRotationAxes.x = value; }
        public bool constrainedRotationYAxis { get => m_ConstrainedRotationAxes.y; set => m_ConstrainedRotationAxes.y = value; }
        public bool constrainedRotationZAxis { get => m_ConstrainedRotationAxes.z; set => m_ConstrainedRotationAxes.z = value; }

        public bool maintainPositionOffset { get => m_MaintainPositionOffset; set => m_MaintainPositionOffset = value; }
        public bool maintainRotationOffset { get => m_MaintainRotationOffset; set => m_MaintainRotationOffset = value; }

        string IMultiParentConstraintData.sourceObjectsProperty => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_SourceObjects));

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
            m_ConstrainedPositionAxes = new Vector3Bool(true);
            m_ConstrainedRotationAxes = new Vector3Bool(true);
            m_MaintainPositionOffset = false;
            m_MaintainRotationOffset = false;
        }
    }

    [AddComponentMenu("Animation Rigging/Multi-Parent Constraint")]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.4/manual/constraints/MultiParentConstraint.html")]
    public class MultiParentConstraint : RigConstraint<MultiParentConstraintJob, MultiParentConstraintData, MultiParentConstraintJobBinder<MultiParentConstraintData>>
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
