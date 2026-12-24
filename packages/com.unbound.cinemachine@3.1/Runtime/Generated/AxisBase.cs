// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    [System.Serializable]
    public partial struct AxisBase
    {
        public float m_MaxValue;
        public float m_MinValue;
        public float m_Value;
        public bool m_Wrap;
    public void Validate() { }
    }
}
