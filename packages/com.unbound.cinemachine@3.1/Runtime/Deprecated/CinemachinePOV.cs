// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial class CinemachinePOV : Unity.Cinemachine.CinemachineComponentBase, Unity.Cinemachine.AxisState.IRequiresInput, Unity.Cinemachine.CinemachineFreeLookModifier.IModifierValueSource
    {
        [UnityEngine.HideInInspector]
        public bool m_ApplyBeforeBody;
        public Unity.Cinemachine.AxisState m_HorizontalAxis;
        public Unity.Cinemachine.AxisState.Recentering m_HorizontalRecentering;
        public Unity.Cinemachine.CinemachinePOV.RecenterTargetMode m_RecenterTarget;
        public Unity.Cinemachine.AxisState m_VerticalAxis;
        public Unity.Cinemachine.AxisState.Recentering m_VerticalRecentering;
        public override bool IsValid { get => default; }
        public override Unity.Cinemachine.CinemachineCore.Stage Stage { get => default; }
        float Unity.Cinemachine.CinemachineFreeLookModifier.IModifierValueSource.NormalizedModifierValue { get => default; }
        public CinemachinePOV() { }
    public override void ForceCameraPosition(UnityEngine.Vector3 pos, UnityEngine.Quaternion rot) { }
    public UnityEngine.Vector2 GetRecenterTarget() { return default; }
    public override void MutateCameraState(ref Unity.Cinemachine.CameraState curState, float deltaTime) { }
    protected override void OnEnable() { }
    public override bool OnTransitionFromCamera(Unity.Cinemachine.ICinemachineCamera fromCam, UnityEngine.Vector3 worldUp, float deltaTime) { return default; }
    public override void PrePipelineMutateCameraState(ref Unity.Cinemachine.CameraState state, float deltaTime) { }
     bool Unity.Cinemachine.AxisState.IRequiresInput.RequiresInput() { return default; }

        public enum RecenterTargetMode
        {
            None = 0,
            FollowTargetForward = 1,
            LookAtTargetForward = 2,
        }
    }
}
