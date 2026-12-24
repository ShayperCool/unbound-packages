// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public abstract partial class CinemachinePathBase : UnityEngine.MonoBehaviour
    {
        public Unity.Cinemachine.CinemachinePathBase.Appearance m_Appearance;
        public int m_Resolution;
        public abstract int DistanceCacheSampleStepsPerSegment { get; }
        public abstract bool Looped { get; }
        public abstract float MaxPos { get; }
        public abstract float MinPos { get; }
        public float PathLength { get => default; }
    public bool DistanceCacheIsValid() { return default; }
    public abstract UnityEngine.Quaternion EvaluateLocalOrientation(float pos);
    public abstract UnityEngine.Vector3 EvaluateLocalPosition(float pos);
    public abstract UnityEngine.Vector3 EvaluateLocalTangent(float pos);
    public UnityEngine.Quaternion EvaluateOrientationAtUnit(float pos, Unity.Cinemachine.CinemachinePathBase.PositionUnits units) { return default; }
    public virtual UnityEngine.Quaternion EvaluateOrientation(float pos) { return default; }
    public UnityEngine.Vector3 EvaluatePositionAtUnit(float pos, Unity.Cinemachine.CinemachinePathBase.PositionUnits units) { return default; }
    public virtual UnityEngine.Vector3 EvaluatePosition(float pos) { return default; }
    public UnityEngine.Vector3 EvaluateTangentAtUnit(float pos, Unity.Cinemachine.CinemachinePathBase.PositionUnits units) { return default; }
    public virtual UnityEngine.Vector3 EvaluateTangent(float pos) { return default; }
    public virtual float FindClosestPoint(UnityEngine.Vector3 p, int startSegment, int searchRadius, int stepsPerSegment) { return default; }
    public float FromPathNativeUnits(float pos, Unity.Cinemachine.CinemachinePathBase.PositionUnits units) { return default; }
    public virtual void InvalidateDistanceCache() { }
    public float MaxUnit(Unity.Cinemachine.CinemachinePathBase.PositionUnits units) { return default; }
    public float MinUnit(Unity.Cinemachine.CinemachinePathBase.PositionUnits units) { return default; }
    protected virtual void OnEnable() { }
    public float StandardizePathDistance(float distance) { return default; }
    public virtual float StandardizePos(float pos) { return default; }
    public virtual float StandardizeUnit(float pos, Unity.Cinemachine.CinemachinePathBase.PositionUnits units) { return default; }
    public float ToNativePathUnits(float pos, Unity.Cinemachine.CinemachinePathBase.PositionUnits units) { return default; }

        [System.Serializable]
        public partial class Appearance
        {
            public UnityEngine.Color inactivePathColor;
            public UnityEngine.Color pathColor;
            public float width;
            public Appearance() { }
        }

        public enum PositionUnits
        {
            PathUnits = 0,
            Distance = 1,
            Normalized = 2,
        }
    }
}
