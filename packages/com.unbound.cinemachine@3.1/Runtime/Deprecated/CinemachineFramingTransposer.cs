// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial class CinemachineFramingTransposer : Unity.Cinemachine.CinemachineComponentBase
    {
        public Unity.Cinemachine.CinemachineFramingTransposer.AdjustmentMode m_AdjustmentMode;
        public float m_BiasX;
        public float m_BiasY;
        public float m_CameraDistance;
        public bool m_CenterOnActivate;
        [UnityEngine.Serialization.FormerlySerializedAs("m_DistanceDeadZoneSize")]
        public float m_DeadZoneDepth;
        public float m_DeadZoneHeight;
        public float m_DeadZoneWidth;
        [UnityEngine.Serialization.FormerlySerializedAs("m_FramingMode")]
        public Unity.Cinemachine.CinemachineFramingTransposer.FramingMode m_GroupFramingMode;
        public float m_GroupFramingSize;
        public bool m_LookaheadIgnoreY;
        public float m_LookaheadSmoothing;
        public float m_LookaheadTime;
        public float m_MaxDollyIn;
        public float m_MaxDollyOut;
        public float m_MaximumDistance;
        public float m_MaximumFOV;
        public float m_MaximumOrthoSize;
        public float m_MinimumDistance;
        public float m_MinimumFOV;
        public float m_MinimumOrthoSize;
        public float m_ScreenX;
        public float m_ScreenY;
        public float m_SoftZoneHeight;
        public float m_SoftZoneWidth;
        public bool m_TargetMovementOnly;
        public UnityEngine.Vector3 m_TrackedObjectOffset;
        public bool m_UnlimitedSoftZone;
        public float m_XDamping;
        public float m_YDamping;
        public float m_ZDamping;
        public override bool BodyAppliesAfterAim { get => default; }
        public override bool IsValid { get => default; }
        public UnityEngine.Bounds LastBounds { get => default; }
        public UnityEngine.Matrix4x4 LastBoundsMatrix { get => default; }
        public override Unity.Cinemachine.CinemachineCore.Stage Stage { get => default; }
        public UnityEngine.Vector3 TrackedPoint { get => default; }
        public CinemachineFramingTransposer() { }
    public override void ForceCameraPosition(UnityEngine.Vector3 pos, UnityEngine.Quaternion rot) { }
    public override float GetMaxDampTime() { return default; }
    public override void MutateCameraState(ref Unity.Cinemachine.CameraState curState, float deltaTime) { }
    public override void OnTargetObjectWarped(UnityEngine.Transform target, UnityEngine.Vector3 positionDelta) { }
    public override bool OnTransitionFromCamera(Unity.Cinemachine.ICinemachineCamera fromCam, UnityEngine.Vector3 worldUp, float deltaTime) { return default; }

        public enum AdjustmentMode
        {
            ZoomOnly = 0,
            DollyOnly = 1,
            DollyThenZoom = 2,
        }

        public enum FramingMode
        {
            Horizontal = 0,
            Vertical = 1,
            HorizontalAndVertical = 2,
            None = 3,
        }
    }
}
