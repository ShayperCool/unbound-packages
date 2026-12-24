// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public partial struct OccluderSubviewUpdate
    {
        public global::UnityEngine.Vector2Int depthOffset;
        public int depthSliceIndex;
        public global::UnityEngine.Matrix4x4 gpuProjMatrix;
        public global::UnityEngine.Matrix4x4 invViewMatrix;
        public int subviewIndex;
        public global::UnityEngine.Matrix4x4 viewMatrix;
        public global::UnityEngine.Vector3 viewOffsetWorldSpace;
        public OccluderSubviewUpdate(int subviewIndex) : this()
        {
            this.subviewIndex = subviewIndex;
            gpuProjMatrix = invViewMatrix = viewMatrix = Matrix4x4.identity;
        }
    }
}
