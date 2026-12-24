// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial class CinemachineGroupComposer : Unity.Cinemachine.CinemachineComposer
    {
        public Unity.Cinemachine.CinemachineGroupComposer.AdjustmentMode m_AdjustmentMode;
        public float m_FrameDamping;
        public Unity.Cinemachine.CinemachineGroupComposer.FramingMode m_FramingMode;
        public float m_GroupFramingSize;
        public float m_MaxDollyIn;
        public float m_MaxDollyOut;
        public float m_MaximumDistance;
        public float m_MaximumFOV;
        public float m_MaximumOrthoSize;
        public float m_MinimumDistance;
        public float m_MinimumFOV;
        public float m_MinimumOrthoSize;
        public UnityEngine.Bounds LastBounds { get => default; }
        public UnityEngine.Matrix4x4 LastBoundsMatrix { get => default; }
        public CinemachineGroupComposer() { }
    public override float GetMaxDampTime() { return default; }
    public override void MutateCameraState(ref Unity.Cinemachine.CameraState curState, float deltaTime) { }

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
        }
    }
}
