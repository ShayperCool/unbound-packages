using System;

namespace UnityEngine.Animations.Rigging
{
    public interface ITwistChainConstraintData
    {
        Transform root { get; }
        Transform tip { get; }
        Transform rootTarget { get; }
        Transform tipTarget { get; }
        AnimationCurve curve { get; }
    }

    [Serializable]
    public struct TwistChainConstraintData : IAnimationJobData, ITwistChainConstraintData
    {
        [SerializeField] private Transform m_Root;
        [SerializeField] private Transform m_Tip;
        [SyncSceneToStream, SerializeField] private Transform m_RootTarget;
        [SyncSceneToStream, SerializeField] private Transform m_TipTarget;
        [SerializeField] private AnimationCurve m_Curve;

        public Transform root { get => m_Root; set => m_Root = value; }
        public Transform tip { get => m_Tip; set => m_Tip = value; }
        public Transform rootTarget { get => m_RootTarget; set => m_RootTarget = value; }
        public Transform tipTarget { get => m_TipTarget; set => m_TipTarget = value; }
        public AnimationCurve curve { get => m_Curve; set => m_Curve = value; }

        bool IAnimationJobData.IsValid()
        {
            return m_Root != null && m_Tip != null && m_Tip.IsChildOf(m_Root)
                && m_RootTarget != null && m_TipTarget != null && m_Curve != null;
        }

        void IAnimationJobData.SetDefaultValues()
        {
            m_Root = null;
            m_Tip = null;
            m_RootTarget = null;
            m_TipTarget = null;
            m_Curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        }
    }

    [AddComponentMenu("Animation Rigging/Twist Chain Constraint")]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.4/manual/constraints/TwistChainConstraint.html")]
    public class TwistChainConstraint : RigConstraint<TwistChainConstraintJob, TwistChainConstraintData, TwistChainConstraintJobBinder<TwistChainConstraintData>>
    {
    }
}
