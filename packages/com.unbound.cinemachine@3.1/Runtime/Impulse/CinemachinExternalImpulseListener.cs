// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial class CinemachineExternalImpulseListener : UnityEngine.MonoBehaviour
    {
        [UnityEngine.Serialization.FormerlySerializedAs("m_ChannelMask")]
        public int ChannelMask;
        [UnityEngine.Serialization.FormerlySerializedAs("m_Gain")]
        public float Gain;
        [UnityEngine.Serialization.FormerlySerializedAs("m_ReactionSettings")]
        public Unity.Cinemachine.CinemachineImpulseListener.ImpulseReaction ReactionSettings;
        [UnityEngine.Serialization.FormerlySerializedAs("m_Use2DDistance")]
        public bool Use2DDistance;
        [UnityEngine.Serialization.FormerlySerializedAs("m_UseLocalSpace")]
        public bool UseLocalSpace;
        public CinemachineExternalImpulseListener() { }
    }
}
