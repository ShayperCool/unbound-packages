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
        public float xPositionAdjustment { get { return default(float); } set { } }
        public float yPositionAdjustment { get { return default(float); } set { } }
        public MarkPositionAdjustment(float x, float y) { this = default(MarkPositionAdjustment); }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
