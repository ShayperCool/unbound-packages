// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    [System.Serializable]
    public partial struct LookaheadSettings
    {
        public bool Enabled;
        public bool IgnoreY;
        public float Smoothing;
        public float Time;
    }
}
