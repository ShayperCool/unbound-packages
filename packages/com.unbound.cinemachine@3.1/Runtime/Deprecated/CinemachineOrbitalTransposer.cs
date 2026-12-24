// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial class CinemachineOrbitalTransposer : Unity.Cinemachine.CinemachineTransposer, Unity.Cinemachine.AxisState.IRequiresInput
    {
        public Unity.Cinemachine.CinemachineOrbitalTransposer.Heading m_Heading;
        [UnityEngine.HideInInspector]
        [UnityEngine.Serialization.FormerlySerializedAs("m_HeadingIsSlave")]
        public bool m_HeadingIsDriven;
        public Unity.Cinemachine.AxisState.Recentering m_RecenterToTargetHeading;
        public Unity.Cinemachine.AxisState m_XAxis;
        [UnityEngine.SerializeField]
        [UnityEngine.HideInInspector]
        [UnityEngine.Serialization.FormerlySerializedAs("m_Radius")]
        private float m_LegacyRadius;
        [UnityEngine.SerializeField]
        [UnityEngine.HideInInspector]
        [UnityEngine.Serialization.FormerlySerializedAs("m_HeightOffset")]
        private float m_LegacyHeightOffset;
        [UnityEngine.SerializeField]
        [UnityEngine.HideInInspector]
        [UnityEngine.Serialization.FormerlySerializedAs("m_HeadingBias")]
        private float m_LegacyHeadingBias;
        public CinemachineOrbitalTransposer() { }
    public override void ForceCameraPosition(UnityEngine.Vector3 pos, UnityEngine.Quaternion rot) { }
    public float GetAxisClosestValue(UnityEngine.Vector3 cameraPos, UnityEngine.Vector3 up) { return default; }
    public override void MutateCameraState(ref Unity.Cinemachine.CameraState curState, float deltaTime) { }
    protected override void OnEnable() { }
    public override void OnTargetObjectWarped(UnityEngine.Transform target, UnityEngine.Vector3 positionDelta) { }
    public override bool OnTransitionFromCamera(Unity.Cinemachine.ICinemachineCamera fromCam, UnityEngine.Vector3 worldUp, float deltaTime) { return default; }
    protected override void OnValidate() { }
    public float UpdateHeading(float deltaTime, UnityEngine.Vector3 up, ref Unity.Cinemachine.AxisState axis) { return default; }
    public float UpdateHeading(float deltaTime, UnityEngine.Vector3 up, ref Unity.Cinemachine.AxisState axis, ref Unity.Cinemachine.AxisState.Recentering recentering, bool isLive) { return default; }
     bool Unity.Cinemachine.AxisState.IRequiresInput.RequiresInput() { return default; }

        [System.Serializable]
        public partial struct Heading
        {
            [UnityEngine.Serialization.FormerlySerializedAs("m_HeadingBias")]
            public float m_Bias;
            [UnityEngine.Serialization.FormerlySerializedAs("m_HeadingDefinition")]
            public Unity.Cinemachine.CinemachineOrbitalTransposer.Heading.HeadingDefinition m_Definition;
            public int m_VelocityFilterStrength;
            public Heading(Unity.Cinemachine.CinemachineOrbitalTransposer.Heading.HeadingDefinition def, int filterStrength, float bias) { this = default; }

            public enum HeadingDefinition
            {
                PositionDelta = 0,
                Velocity = 1,
                TargetForward = 2,
                WorldForward = 3,
            }
        }
    }
}
