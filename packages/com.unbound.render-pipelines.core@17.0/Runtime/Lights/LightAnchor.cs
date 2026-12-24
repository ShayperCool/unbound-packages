// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine
{
    [global::System.Serializable]
    public partial class LightAnchor : global::UnityEngine.MonoBehaviour
    {
        [global::UnityEngine.SerializeField]
        private float m_Distance;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.LightAnchor.UpDirection m_FrameSpace;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Transform m_AnchorPositionOverride;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Vector3 m_AnchorPositionOffset;
        [global::UnityEngine.SerializeField]
        private float m_Yaw;
        [global::UnityEngine.SerializeField]
        private float m_Pitch;
        [global::UnityEngine.SerializeField]
        private float m_Roll;
        public LightAnchor() {  }
        public global::UnityEngine.Vector3 anchorPosition { get => default; }
        public static float NormalizeAngleDegree(float angle) { return default; }
        public void SynchronizeOnTransform(global::UnityEngine.Camera camera) {  }
        public void UpdateTransform(global::UnityEngine.Camera camera, global::UnityEngine.Vector3 anchor) {  }
        public enum UpDirection
        {
            World = 0,
            Local = 1,
        }
    }
}
