// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::UnityEngine.ExecuteAlways]
    [global::System.Serializable]
    public partial class ProbeVolume : global::UnityEngine.MonoBehaviour
    {
        internal enum Version { Initial = 0, Latest = 1 }
        public bool fillEmptySpaces;
        [global::System.Obsolete("Use mode instead", false)]
        [global::UnityEngine.SerializeField]
        public bool globalVolume;
        public int highestSubdivLevelOverride;
        public int lowestSubdivLevelOverride;
        public float minRendererVolumeSize;
        public global::UnityEngine.Rendering.ProbeVolume.Mode mode;
        public global::UnityEngine.LayerMask objectLayerMask;
        public bool overrideRendererFilters;
        public bool overridesSubdivLevels;
        public global::UnityEngine.Vector3 size;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.ProbeVolume.Version version;
        [global::UnityEngine.SerializeField]
        internal bool mightNeedRebaking;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.Matrix4x4 cachedTransform;
        [global::UnityEngine.SerializeField]
        internal int cachedHashCode;
        public ProbeVolume() {  }
        public global::UnityEngine.Vector3 GetExtents() { return default; }
        public override int GetHashCode() { return default; }
        public global::UnityEngine.Matrix4x4 GetVolume() { return default; }
        public enum Mode
        {
            Global = 0,
            Scene = 1,
            Local = 2,
        }
    }
}
