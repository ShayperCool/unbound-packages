// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
#if CINEMACHINE_PHYSICS
namespace Unity.Cinemachine
{
    [UnityEngine.DisallowMultipleComponent]
    [UnityEngine.ExecuteAlways]
    public partial class CinemachineCollider : Unity.Cinemachine.CinemachineExtension, Unity.Cinemachine.IShotQualityEvaluator
    {
        [UnityEngine.Serialization.FormerlySerializedAs("m_PreserveLineOfSight")]
        public bool m_AvoidObstacles;
        public float m_CameraRadius;
        public UnityEngine.LayerMask m_CollideAgainst;
        [UnityEngine.Serialization.FormerlySerializedAs("m_Smoothing")]
        public float m_Damping;
        public float m_DampingWhenOccluded;
        [UnityEngine.Serialization.FormerlySerializedAs("m_LineOfSightFeelerDistance")]
        public float m_DistanceLimit;
        public string m_IgnoreTag;
        public int m_MaximumEffort;
        public float m_MinimumDistanceFromTarget;
        public float m_MinimumOcclusionTime;
        public float m_OptimalTargetDistance;
        public float m_SmoothingTime;
        public Unity.Cinemachine.CinemachineCollider.ResolutionStrategy m_Strategy;
        public UnityEngine.LayerMask m_TransparentLayers;
        public CinemachineCollider() { }
    public bool CameraWasDisplaced(Unity.Cinemachine.CinemachineVirtualCameraBase vcam) { return default; }
    public float GetCameraDisplacementDistance(Unity.Cinemachine.CinemachineVirtualCameraBase vcam) { return default; }
    public override float GetMaxDampTime() { return default; }
    public bool IsTargetObscured(Unity.Cinemachine.CinemachineVirtualCameraBase vcam) { return default; }
    protected override void OnDestroy() { }
    protected override void PostPipelineStageCallback(Unity.Cinemachine.CinemachineVirtualCameraBase vcam, Unity.Cinemachine.CinemachineCore.Stage stage, ref Unity.Cinemachine.CameraState state, float deltaTime) { }

        public enum ResolutionStrategy
        {
            PullCameraForward = 0,
            PreserveCameraHeight = 1,
            PreserveCameraDistance = 2,
        }
    }
}
#endif
