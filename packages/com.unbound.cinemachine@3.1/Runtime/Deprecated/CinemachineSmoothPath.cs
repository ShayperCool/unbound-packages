// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    [UnityEngine.DisallowMultipleComponent]
    public partial class CinemachineSmoothPath : Unity.Cinemachine.CinemachinePathBase
    {
        public bool m_Looped;
        public Unity.Cinemachine.CinemachineSmoothPath.Waypoint[] m_Waypoints;
        public override int DistanceCacheSampleStepsPerSegment { get => default; }
        public override bool Looped { get => default; }
        public override float MaxPos { get => default; }
        public override float MinPos { get => default; }
        public CinemachineSmoothPath() { }
    public override UnityEngine.Quaternion EvaluateLocalOrientation(float pos) { return default; }
    public override UnityEngine.Vector3 EvaluateLocalPosition(float pos) { return default; }
    public override UnityEngine.Vector3 EvaluateLocalTangent(float pos) { return default; }
    public override void InvalidateDistanceCache() { }

        [System.Serializable]
        public partial struct Waypoint
        {
            public UnityEngine.Vector3 position;
            public float roll;
        }
    }
}
