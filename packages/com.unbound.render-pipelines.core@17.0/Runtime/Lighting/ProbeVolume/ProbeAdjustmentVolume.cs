// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::UnityEngine.ExecuteAlways]
    [global::System.Serializable]
    public partial class ProbeAdjustmentVolume : global::UnityEngine.MonoBehaviour, global::UnityEngine.ISerializationCallbackReceiver
    {
        internal enum Version { Initial = 0, Latest = 1 }
        public int directSampleCount;
        public float geometryBias;
        public int indirectSampleCount;
        public float intensityScale;
        [global::System.Obsolete("Use mode", false)]
        public bool invalidateProbes;
        public int maxBounces;
        public global::UnityEngine.Rendering.ProbeAdjustmentVolume.Mode mode;
        public float overriddenDilationThreshold;
        [global::System.Obsolete("Use mode", false)]
        public bool overrideDilationThreshold;
        public float radius;
        public float rayOriginBias;
        public byte renderingLayerMask;
        public global::UnityEngine.Rendering.ProbeAdjustmentVolume.RenderingLayerMaskOperation renderingLayerMaskOperation;
        public int sampleCountMultiplier;
        public global::UnityEngine.Rendering.ProbeAdjustmentVolume.Shape shape;
        public global::UnityEngine.Vector3 size;
        public global::UnityEngine.Vector3 skyDirection;
        public int skyOcclusionMaxBounces;
        public int skyOcclusionSampleCount;
        public float virtualOffsetDistance;
        public global::UnityEngine.Vector3 virtualOffsetRotation;
        public float virtualOffsetThreshold;
        [global::UnityEngine.SerializeField]
        internal int cachedHashCode;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.ProbeAdjustmentVolume.Version version;
        public ProbeAdjustmentVolume() {  }
        public global::UnityEngine.Vector3 GetExtents() { return default; }
        public override int GetHashCode() { return default; }
        void UnityEngine.ISerializationCallbackReceiver.OnAfterDeserialize() {  }
        void UnityEngine.ISerializationCallbackReceiver.OnBeforeSerialize() {  }
        public enum Mode
        {
            InvalidateProbes = 0,
            OverrideValidityThreshold = 1,
            ApplyVirtualOffset = 2,
            OverrideVirtualOffsetSettings = 3,
            OverrideSkyDirection = 4,
            OverrideSampleCount = 5,
            OverrideRenderingLayerMask = 6,
            IntensityScale = 99,
        }
        public enum RenderingLayerMaskOperation
        {
            Override = 0,
            Add = 1,
            Remove = 2,
        }
        public enum Shape
        {
            Box = 0,
            Sphere = 1,
        }
    }
}
