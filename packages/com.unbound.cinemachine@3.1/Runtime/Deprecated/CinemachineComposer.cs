// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial class CinemachineComposer : Unity.Cinemachine.CinemachineComponentBase
    {
        public float m_BiasX;
        public float m_BiasY;
        public bool m_CenterOnActivate;
        public float m_DeadZoneHeight;
        public float m_DeadZoneWidth;
        public float m_HorizontalDamping;
        public bool m_LookaheadIgnoreY;
        public float m_LookaheadSmoothing;
        public float m_LookaheadTime;
        public float m_ScreenX;
        public float m_ScreenY;
        public float m_SoftZoneHeight;
        public float m_SoftZoneWidth;
        public UnityEngine.Vector3 m_TrackedObjectOffset;
        public float m_VerticalDamping;
        public override bool IsValid { get => default; }
        public override Unity.Cinemachine.CinemachineCore.Stage Stage { get => default; }
        public UnityEngine.Vector3 TrackedPoint { get => default; }
        public CinemachineComposer() { }
    public override void ForceCameraPosition(UnityEngine.Vector3 pos, UnityEngine.Quaternion rot) { }
    protected virtual UnityEngine.Vector3 GetLookAtPointAndSetTrackedPoint(UnityEngine.Vector3 lookAt, UnityEngine.Vector3 up, float deltaTime) { return default; }
    public override float GetMaxDampTime() { return default; }
    public override void MutateCameraState(ref Unity.Cinemachine.CameraState curState, float deltaTime) { }
    public override void OnTargetObjectWarped(UnityEngine.Transform target, UnityEngine.Vector3 positionDelta) { }
    public override void PrePipelineMutateCameraState(ref Unity.Cinemachine.CameraState curState, float deltaTime) { }
    }
}
