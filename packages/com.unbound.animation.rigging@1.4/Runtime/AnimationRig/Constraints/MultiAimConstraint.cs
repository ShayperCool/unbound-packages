using System;

namespace UnityEngine.Animations.Rigging
{
    public interface IMultiAimConstraintData
    {
        Transform constrainedObject { get; }
        WeightedTransformArray sourceObjects { get; }
        string sourceObjectsProperty { get; }
        Vector3 aimAxis { get; }
        Vector3 upAxis { get; }
        int worldUpType { get; }
        Vector3 worldUpAxis { get; }
        Transform worldUpObject { get; }
        bool maintainOffset { get; }
        bool constrainedXAxis { get; }
        bool constrainedYAxis { get; }
        bool constrainedZAxis { get; }
        string minLimitFloatProperty { get; }
        string maxLimitFloatProperty { get; }
        string offsetVector3Property { get; }
    }

    [Serializable]
    public struct MultiAimConstraintData : IAnimationJobData, IMultiAimConstraintData
    {
        public enum Axis
        {
            X = 0,
            X_NEG = 1,
            Y = 2,
            Y_NEG = 3,
            Z = 4,
            Z_NEG = 5
        }

        public enum WorldUpType
        {
            None = 0,
            SceneUp = 1,
            ObjectUp = 2,
            ObjectRotationUp = 3,
            Vector = 4
        }

        internal const float k_MinLimit = -180f;
        internal const float k_MaxLimit = 180f;

        [SerializeField] private Transform m_ConstrainedObject;
        [SyncSceneToStream, SerializeField, WeightRange(0f, 1f)] private WeightedTransformArray m_SourceObjects;

        [SyncSceneToStream, SerializeField] private Vector3 m_Offset;
        [SyncSceneToStream, SerializeField, Range(k_MinLimit, k_MaxLimit)] private float m_MinLimit;
        [SyncSceneToStream, SerializeField, Range(k_MinLimit, k_MaxLimit)] private float m_MaxLimit;

        [SerializeField] private Axis m_AimAxis;
        [SerializeField] private Axis m_UpAxis;
        [SerializeField] private WorldUpType m_WorldUpType;
        [SyncSceneToStream, SerializeField] private Transform m_WorldUpObject;
        [SerializeField] private Axis m_WorldUpAxis;

        [SerializeField] private bool m_MaintainOffset;
        [SerializeField] private Vector3Bool m_ConstrainedAxes;

        public Transform constrainedObject { get => m_ConstrainedObject; set => m_ConstrainedObject = value; }
        public WeightedTransformArray sourceObjects { get => m_SourceObjects; set => m_SourceObjects = value; }
        public Vector3 offset { get => m_Offset; set => m_Offset = value; }

        public Vector2 limits
        {
            get => new Vector2(m_MinLimit, m_MaxLimit);
            set
            {
                m_MinLimit = Mathf.Clamp(value.x, k_MinLimit, k_MaxLimit);
                m_MaxLimit = Mathf.Clamp(value.y, k_MinLimit, k_MaxLimit);
            }
        }

        public Axis aimAxis { get => m_AimAxis; set => m_AimAxis = value; }
        public Axis upAxis { get => m_UpAxis; set => m_UpAxis = value; }
        public WorldUpType worldUpType { get => m_WorldUpType; set => m_WorldUpType = value; }
        public Transform worldUpObject { get => m_WorldUpObject; set => m_WorldUpObject = value; }
        public Axis worldUpAxis { get => m_WorldUpAxis; set => m_WorldUpAxis = value; }
        public bool maintainOffset { get => m_MaintainOffset; set => m_MaintainOffset = value; }

        public bool constrainedXAxis { get => m_ConstrainedAxes.x; set => m_ConstrainedAxes.x = value; }
        public bool constrainedYAxis { get => m_ConstrainedAxes.y; set => m_ConstrainedAxes.y = value; }
        public bool constrainedZAxis { get => m_ConstrainedAxes.z; set => m_ConstrainedAxes.z = value; }

        Vector3 IMultiAimConstraintData.aimAxis => AxisToVector(m_AimAxis);
        Vector3 IMultiAimConstraintData.upAxis => AxisToVector(m_UpAxis);
        int IMultiAimConstraintData.worldUpType => (int)m_WorldUpType;
        Vector3 IMultiAimConstraintData.worldUpAxis => AxisToVector(m_WorldUpAxis);
        string IMultiAimConstraintData.sourceObjectsProperty => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_SourceObjects));
        string IMultiAimConstraintData.minLimitFloatProperty => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_MinLimit));
        string IMultiAimConstraintData.maxLimitFloatProperty => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_MaxLimit));
        string IMultiAimConstraintData.offsetVector3Property => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_Offset));

        private static Vector3 AxisToVector(Axis axis)
        {
            switch (axis)
            {
                case Axis.X: return Vector3.right;
                case Axis.X_NEG: return Vector3.left;
                case Axis.Y: return Vector3.up;
                case Axis.Y_NEG: return Vector3.down;
                case Axis.Z: return Vector3.forward;
                case Axis.Z_NEG: return Vector3.back;
                default: return Vector3.forward;
            }
        }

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
            m_MinLimit = k_MinLimit;
            m_MaxLimit = k_MaxLimit;
            m_AimAxis = Axis.Z;
            m_UpAxis = Axis.Y;
            m_WorldUpType = WorldUpType.None;
            m_WorldUpObject = null;
            m_WorldUpAxis = Axis.Y;
            m_MaintainOffset = false;
            m_ConstrainedAxes = new Vector3Bool(true);
        }
    }

    [AddComponentMenu("Animation Rigging/Multi-Aim Constraint")]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.4/manual/constraints/MultiAimConstraint.html")]
    public class MultiAimConstraint : RigConstraint<MultiAimConstraintJob, MultiAimConstraintData, MultiAimConstraintJobBinder<MultiAimConstraintData>>
    {
        protected override void OnValidate()
        {
            base.OnValidate();
            var weights = m_Data.sourceObjects;
            WeightedTransformArray.OnValidate(ref weights, 0f, 1f);
            m_Data.sourceObjects = weights;
            m_Data.limits = new Vector2(
                Mathf.Clamp(m_Data.limits.x, MultiAimConstraintData.k_MinLimit, MultiAimConstraintData.k_MaxLimit),
                Mathf.Clamp(m_Data.limits.y, MultiAimConstraintData.k_MinLimit, MultiAimConstraintData.k_MaxLimit));
        }
    }
}
