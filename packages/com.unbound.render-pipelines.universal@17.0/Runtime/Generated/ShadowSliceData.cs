// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public partial struct ShadowSliceData
    {
        public int offsetX;
        public int offsetY;
        public global::UnityEngine.Matrix4x4 projectionMatrix;
        public int resolution;
        public global::UnityEngine.Matrix4x4 shadowTransform;
        public global::UnityEngine.Rendering.ShadowSplitData splitData;
        public global::UnityEngine.Matrix4x4 viewMatrix;
        public void Clear()
        {
            offsetX = 0;
            offsetY = 0;
            resolution = 0;
            viewMatrix = global::UnityEngine.Matrix4x4.identity;
            projectionMatrix = global::UnityEngine.Matrix4x4.identity;
            shadowTransform = global::UnityEngine.Matrix4x4.identity;
            splitData = default;
        }
    }

}
