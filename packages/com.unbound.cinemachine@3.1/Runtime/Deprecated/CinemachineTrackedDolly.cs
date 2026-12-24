// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial class CinemachineTrackedDolly : Unity.Cinemachine.CinemachineComponentBase
    {
        public Unity.Cinemachine.CinemachineTrackedDolly.AutoDolly m_AutoDolly;
        public Unity.Cinemachine.CinemachineTrackedDolly.CameraUpMode m_CameraUp;
        public Unity.Cinemachine.CinemachinePathBase m_Path;
        public UnityEngine.Vector3 m_PathOffset;
        public float m_PathPosition;
        public float m_PitchDamping;
        public Unity.Cinemachine.CinemachinePathBase.PositionUnits m_PositionUnits;
        public float m_RollDamping;
        public float m_XDamping;
        public float m_YDamping;
        public float m_YawDamping;
        public float m_ZDamping;
        public override bool IsValid { get => default; }
        public override Unity.Cinemachine.CinemachineCore.Stage Stage { get => default; }
        public CinemachineTrackedDolly() { }
    public override float GetMaxDampTime() { return default; }
    public override void MutateCameraState(ref Unity.Cinemachine.CameraState curState, float deltaTime) { }

        [System.Serializable]
        public partial struct AutoDolly
        {
            public bool m_Enabled;
            public float m_PositionOffset;
            public int m_SearchRadius;
            [UnityEngine.Serialization.FormerlySerializedAs("m_StepsPerSegment")]
            public int m_SearchResolution;
            public AutoDolly(bool enabled, float positionOffset, int searchRadius, int stepsPerSegment) { this = default; }
        }

        public enum CameraUpMode
        {
            Default = 0,
            Path = 1,
            PathNoRoll = 2,
            FollowTarget = 3,
            FollowTargetNoRoll = 4,
        }
    }
}
