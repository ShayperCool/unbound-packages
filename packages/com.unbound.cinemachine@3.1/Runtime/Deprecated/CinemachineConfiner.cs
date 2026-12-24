// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
#if CINEMACHINE_PHYSICS || CINEMACHINE_PHYSICS_2D
namespace Unity.Cinemachine
{
    [UnityEngine.DisallowMultipleComponent]
    [UnityEngine.ExecuteAlways]
    public partial class CinemachineConfiner : Unity.Cinemachine.CinemachineExtension
    {
#if CINEMACHINE_PHYSICS_2D
        public UnityEngine.Collider2D m_BoundingShape2D;
#endif
#if CINEMACHINE_PHYSICS
        public UnityEngine.Collider m_BoundingVolume;
#endif
        public Unity.Cinemachine.CinemachineConfiner.Mode m_ConfineMode;
        public bool m_ConfineScreenEdges;
        public float m_Damping;
        public bool IsValid { get => default; }
        public CinemachineConfiner() { }
    public bool CameraWasDisplaced(Unity.Cinemachine.CinemachineVirtualCameraBase vcam) { return default; }
    protected override void ConnectToVcam(bool connect) { }
    public float GetCameraDisplacementDistance(Unity.Cinemachine.CinemachineVirtualCameraBase vcam) { return default; }
    public override float GetMaxDampTime() { return default; }
    public void InvalidateCache() { }
    public void InvalidatePathCache() { }
    protected override void PostPipelineStageCallback(Unity.Cinemachine.CinemachineVirtualCameraBase vcam, Unity.Cinemachine.CinemachineCore.Stage stage, ref Unity.Cinemachine.CameraState state, float deltaTime) { }

        public enum Mode
        {
            Confine2D = 0,
            Confine3D = 1,
        }
    }
}
#endif
