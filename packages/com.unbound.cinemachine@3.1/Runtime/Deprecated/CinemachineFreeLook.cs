// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    [UnityEngine.DisallowMultipleComponent]
    [UnityEngine.ExecuteAlways]
    public partial class CinemachineFreeLook : Unity.Cinemachine.CinemachineVirtualCameraBase, Unity.Cinemachine.AxisState.IRequiresInput, Unity.Cinemachine.ICinemachineMixer
    {
        public Unity.Cinemachine.CinemachineCore.BlendHints BlendHint;
        public static Unity.Cinemachine.CinemachineFreeLook.CreateRigDelegate CreateRigOverride;
        public static Unity.Cinemachine.CinemachineFreeLook.DestroyRigDelegate DestroyRigOverride;
        public Unity.Cinemachine.TargetTracking.BindingMode m_BindingMode;
        [UnityEngine.Serialization.FormerlySerializedAs("m_UseCommonLensSetting")]
        public bool m_CommonLens;
        public UnityEngine.Transform m_Follow;
        public Unity.Cinemachine.CinemachineOrbitalTransposer.Heading m_Heading;
        [UnityEngine.Serialization.FormerlySerializedAs("m_LensAttributes")]
        public Unity.Cinemachine.LegacyLensSettings m_Lens;
        public UnityEngine.Transform m_LookAt;
        public Unity.Cinemachine.CinemachineLegacyCameraEvents.OnCameraLiveEvent m_OnCameraLiveEvent;
        public Unity.Cinemachine.CinemachineFreeLook.Orbit[] m_Orbits;
        public Unity.Cinemachine.AxisState.Recentering m_RecenterToTargetHeading;
        [UnityEngine.Serialization.FormerlySerializedAs("m_SplineTension")]
        public float m_SplineCurvature;
        public Unity.Cinemachine.AxisState m_XAxis;
        public Unity.Cinemachine.AxisState m_YAxis;
        public Unity.Cinemachine.AxisState.Recentering m_YAxisRecentering;
        [UnityEngine.SerializeField]
        [UnityEngine.HideInInspector]
        [UnityEngine.Serialization.FormerlySerializedAs("m_HeadingBias")]
        private float m_LegacyHeadingBias;
        [UnityEngine.SerializeField]
        [UnityEngine.HideInInspector]
        private Unity.Cinemachine.CinemachineFreeLook.LegacyTransitionParams m_LegacyTransitions;
        [UnityEngine.SerializeField]
        [UnityEngine.HideInInspector]
        private Unity.Cinemachine.CinemachineVirtualCamera[] m_Rigs;
        public override UnityEngine.Transform Follow { get => default; set { } }
        protected internal override bool IsDprecated { get => default; }
        public override UnityEngine.Transform LookAt { get => default; set { } }
        public override bool PreviousStateIsValid { get => default; set { } }
        public static string[] RigNames { get => default; }
        public override Unity.Cinemachine.CameraState State { get => default; }
        public CinemachineFreeLook() { }
    public override void ForceCameraPosition(UnityEngine.Vector3 pos, UnityEngine.Quaternion rot) { }
    public UnityEngine.Vector3 GetLocalPositionForCameraFromInput(float t) { return default; }
    public Unity.Cinemachine.CinemachineVirtualCamera GetRig(int i) { return default; }
    public override void InternalUpdateCameraState(UnityEngine.Vector3 worldUp, float deltaTime) { }
    public bool IsLiveChild(Unity.Cinemachine.ICinemachineCamera vcam, bool dominantChildOnly = false) { return default; }
    protected override void OnDestroy() { }
    protected override void OnEnable() { }
    public override void OnTargetObjectWarped(UnityEngine.Transform target, UnityEngine.Vector3 positionDelta) { }
    public override void OnTransitionFromCamera(Unity.Cinemachine.ICinemachineCamera fromCam, UnityEngine.Vector3 worldUp, float deltaTime) { }
    protected internal override void PerformLegacyUpgrade(int streamedVersion) { }
     bool Unity.Cinemachine.AxisState.IRequiresInput.RequiresInput() { return default; }

        public delegate Unity.Cinemachine.CinemachineVirtualCamera CreateRigDelegate(Unity.Cinemachine.CinemachineFreeLook vcam, string name, Unity.Cinemachine.CinemachineVirtualCamera copyFrom);

        public delegate void DestroyRigDelegate(UnityEngine.GameObject rig);

        [System.Serializable]
        internal partial struct LegacyTransitionParams
        {
            [UnityEngine.Serialization.FormerlySerializedAs("m_PositionBlending")]
            public int m_BlendHint;
            public bool m_InheritPosition;
            public Unity.Cinemachine.CinemachineLegacyCameraEvents.OnCameraLiveEvent m_OnCameraLive;
        }

        [System.Serializable]
        public partial struct Orbit
        {
            public float m_Height;
            public float m_Radius;
            public Orbit(float h, float r) { this = default; }
        }
    }
}
