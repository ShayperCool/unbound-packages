using System;

namespace UnityEngine.Animations.Rigging
{
    public interface ITwistCorrectionData
    {
        Transform source { get; }
        WeightedTransformArray twistNodes { get; }
        Vector3 twistAxis { get; }
        string twistNodesProperty { get; }
    }

    [Serializable]
    public struct TwistCorrectionData : IAnimationJobData, ITwistCorrectionData
    {
        public enum Axis
        {
            X = 0,
            Y = 1,
            Z = 2
        }

        [SyncSceneToStream, SerializeField] private Transform m_Source;
        [SerializeField] private Axis m_TwistAxis;
        [SyncSceneToStream, SerializeField, WeightRange(-1f, 1f)] private WeightedTransformArray m_TwistNodes;

        public Transform sourceObject { get => m_Source; set => m_Source = value; }
        public Axis twistAxis { get => m_TwistAxis; set => m_TwistAxis = value; }
        public WeightedTransformArray twistNodes { get => m_TwistNodes; set => m_TwistNodes = value; }

        Transform ITwistCorrectionData.source => m_Source;

        Vector3 ITwistCorrectionData.twistAxis
        {
            get
            {
                switch (m_TwistAxis)
                {
                    case Axis.X: return Vector3.right;
                    case Axis.Y: return Vector3.up;
                    case Axis.Z:
                    default: return Vector3.forward;
                }
            }
        }

        string ITwistCorrectionData.twistNodesProperty => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_TwistNodes));

        bool IAnimationJobData.IsValid()
        {
            if (m_Source == null)
                return false;

            for (int i = 0; i < m_TwistNodes.Count; i++)
            {
                if (m_TwistNodes.GetTransform(i) == null)
                    return false;
            }
            return true;
        }

        void IAnimationJobData.SetDefaultValues()
        {
            m_Source = null;
            m_TwistAxis = Axis.Z;
            m_TwistNodes = new WeightedTransformArray(0);
        }
    }

    [AddComponentMenu("Animation Rigging/Twist Correction")]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.4/manual/constraints/TwistCorrection.html")]
    public class TwistCorrection : RigConstraint<TwistCorrectionJob, TwistCorrectionData, TwistCorrectionJobBinder<TwistCorrectionData>>
    {
        protected override void OnValidate()
        {
            base.OnValidate();
            var nodes = m_Data.twistNodes;
            WeightedTransformArray.OnValidate(ref nodes, -1f, 1f);
            m_Data.twistNodes = nodes;
        }
    }
}
