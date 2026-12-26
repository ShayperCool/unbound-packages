// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    [global::System.Serializable]
    public partial struct MarkPositionAdjustment
    {
        [global::UnityEngine.SerializeField]
        private float m_XPositionAdjustment;
        [global::UnityEngine.SerializeField]
        private float m_YPositionAdjustment;

        public float xPositionAdjustment { get => m_XPositionAdjustment; set => m_XPositionAdjustment = value; }
        public float yPositionAdjustment { get => m_YPositionAdjustment; set => m_YPositionAdjustment = value; }

        public MarkPositionAdjustment(float x, float y)
        {
            m_XPositionAdjustment = x;
            m_YPositionAdjustment = y;
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
