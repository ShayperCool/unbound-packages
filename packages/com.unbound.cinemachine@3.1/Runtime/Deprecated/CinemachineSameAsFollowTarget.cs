// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    [UnityEngine.DisallowMultipleComponent]
    public partial class CinemachineSameAsFollowTarget : Unity.Cinemachine.CinemachineComponentBase
    {
        [UnityEngine.Serialization.FormerlySerializedAs("m_AngularDamping")]
        [UnityEngine.Serialization.FormerlySerializedAs("m_Damping")]
        public float Damping;
        public override bool IsValid { get => default; }
        public override Unity.Cinemachine.CinemachineCore.Stage Stage { get => default; }
        public CinemachineSameAsFollowTarget() { }
    public override float GetMaxDampTime() { return default; }
    public override void MutateCameraState(ref Unity.Cinemachine.CameraState curState, float deltaTime) { }
    }
}
