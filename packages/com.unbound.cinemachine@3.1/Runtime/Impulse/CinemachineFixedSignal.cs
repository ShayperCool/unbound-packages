// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial class CinemachineFixedSignal : Unity.Cinemachine.SignalSourceAsset
    {
        [UnityEngine.Serialization.FormerlySerializedAs("m_XCurve")]
        public UnityEngine.AnimationCurve XCurve;
        [UnityEngine.Serialization.FormerlySerializedAs("m_YCurve")]
        public UnityEngine.AnimationCurve YCurve;
        [UnityEngine.Serialization.FormerlySerializedAs("m_ZCurve")]
        public UnityEngine.AnimationCurve ZCurve;
        public override float SignalDuration { get => default; }
        public CinemachineFixedSignal() { }
    public override void GetSignal(float timeSinceSignalStart, out UnityEngine.Vector3 pos, out UnityEngine.Quaternion rot) { pos = default; rot = default; }
    }
}
