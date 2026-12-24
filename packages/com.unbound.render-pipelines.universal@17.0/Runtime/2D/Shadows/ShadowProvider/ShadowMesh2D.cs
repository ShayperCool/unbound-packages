// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    internal partial class ShadowMesh2D : global::UnityEngine.Rendering.Universal.ShadowShape2D
    {
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.Mesh m_Mesh;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Bounds m_LocalBounds;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.ShadowMesh2D.EdgeProcessing m_EdgeProcessing;
        [global::UnityEngine.SerializeField]
        private float m_TrimEdge;
        [global::UnityEngine.SerializeField]
        private bool m_FlipX;
        [global::UnityEngine.SerializeField]
        private bool m_FlipY;
        [global::UnityEngine.SerializeField]
        private float m_InitialTrim;
        public override void SetDefaultTrim(float trim) { m_TrimEdge = trim; }
        public override void SetShape(global::Unity.Collections.NativeArray<global::UnityEngine.Vector3> vertices, global::Unity.Collections.NativeArray<int> indices, global::Unity.Collections.NativeArray<float> radii, global::UnityEngine.Matrix4x4 transform, global::UnityEngine.Rendering.Universal.ShadowShape2D.WindingOrder windingOrder = global::UnityEngine.Rendering.Universal.ShadowShape2D.WindingOrder.Clockwise, bool allowContraction = true, bool createInteriorGeometry = false) { }
        public override void SetShape(global::Unity.Collections.NativeArray<global::UnityEngine.Vector3> vertices, global::Unity.Collections.NativeArray<int> indices, global::UnityEngine.Rendering.Universal.ShadowShape2D.OutlineTopology outlineTopology, global::UnityEngine.Rendering.Universal.ShadowShape2D.WindingOrder windingOrder = global::UnityEngine.Rendering.Universal.ShadowShape2D.WindingOrder.Clockwise, bool allowContraction = true, bool createInteriorGeometry = false) { }
        public override void GetFlip(out bool flipX, out bool flipY) { flipX = m_FlipX; flipY = false; }
        public override void SetFlip(bool flipX, bool flipY) { m_FlipX = flipX; }

        internal enum EdgeProcessing
        {
            None = 0,
            Clipping = 1,
        }
    }

}
