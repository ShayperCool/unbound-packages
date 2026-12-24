// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public partial struct OcclusionCullingSettings
    {
        public int instanceMultiplier;
        public global::UnityEngine.Rendering.OcclusionTest occlusionTest;
        public int viewInstanceID;
        public OcclusionCullingSettings(int viewInstanceID, global::UnityEngine.Rendering.OcclusionTest occlusionTest) : this()
        {
            this.viewInstanceID = viewInstanceID;
            this.occlusionTest = occlusionTest;
            instanceMultiplier = 1;
        }
    }
}
