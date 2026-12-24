// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial class CinemachineTransposer : Unity.Cinemachine.CinemachineComponentBase
    {
        public float m_AngularDamping;
        public Unity.Cinemachine.TargetTracking.AngularDampingMode m_AngularDampingMode;
        public Unity.Cinemachine.TargetTracking.BindingMode m_BindingMode;
        public UnityEngine.Vector3 m_FollowOffset;
        public float m_PitchDamping;
        public float m_RollDamping;
        public float m_XDamping;
        public float m_YDamping;
        public float m_YawDamping;
        public float m_ZDamping;
        public UnityEngine.Vector3 EffectiveOffset { get => default; }
        public override bool IsValid { get => default; }
        public override Unity.Cinemachine.CinemachineCore.Stage Stage { get => default; }
        protected Unity.Cinemachine.TargetTracking.TrackerSettings TrackerSettings { get => default; }
        public CinemachineTransposer() { }
    public override void ForceCameraPosition(UnityEngine.Vector3 pos, UnityEngine.Quaternion rot) { }
    public override float GetMaxDampTime() { return default; }
    public override void MutateCameraState(ref Unity.Cinemachine.CameraState curState, float deltaTime) { }
    public override void OnTargetObjectWarped(UnityEngine.Transform target, UnityEngine.Vector3 positionDelta) { }
    protected virtual void OnValidate() { }
    }
}
