// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    [UnityEngine.DisallowMultipleComponent]
    [UnityEngine.ExecuteAlways]
    public partial class CinemachineAutoFocus : Unity.Cinemachine.CinemachineExtension
    {
        public UnityEngine.Transform CustomTarget;
        public float Damping;
        public float FocusDepthOffset;
        public Unity.Cinemachine.CinemachineAutoFocus.FocusTrackingMode FocusTarget;
        public CinemachineAutoFocus() { }
    protected override void PostPipelineStageCallback(Unity.Cinemachine.CinemachineVirtualCameraBase vcam, Unity.Cinemachine.CinemachineCore.Stage stage, ref Unity.Cinemachine.CameraState state, float deltaTime) { }

        public enum FocusTrackingMode
        {
            None = 0,
            LookAtTarget = 1,
            FollowTarget = 2,
            CustomTarget = 3,
            Camera = 4,
            ScreenCenter = 5,
        }
    }
}
