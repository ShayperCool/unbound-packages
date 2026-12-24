using UnityEngine;

namespace UnityEditor.U2D.Animation
{
    internal class BoneCache : TransformCache
    {
        [SerializeField]
        private Color32 m_BindPoseColor;

        [SerializeField]
        private Pose m_BindPose;

        [SerializeField]
        private BonePose m_DefaultPose;

        [SerializeField]
        private BoneCache m_ChainedChild;

        [SerializeField]
        private float m_Depth;

        [SerializeField]
        private float m_LocalLength;

        [SerializeField]
        private bool m_IsVisible = true;

        [SerializeField]
        private string m_Guid;
    }
}
