namespace UnityEditor.VFX.Block
{
    internal partial class PositionDepth : global::UnityEditor.VFX.VFXBlock
    {
        public enum CullMode { Default = 0 }
        public enum PositionMode { Default = 0 }
        public global::UnityEditor.VFX.Block.CameraMode camera;
        public global::UnityEditor.VFX.Block.PositionDepth.PositionMode mode;
        public global::UnityEditor.VFX.Block.PositionDepth.CullMode cullMode;
        public bool inheritSceneColor = false;
        public global::UnityEditor.VFX.Block.AttributeCompositionMode compositionPosition = (global::UnityEditor.VFX.Block.AttributeCompositionMode)0;
        public global::UnityEditor.VFX.Block.AttributeCompositionMode compositionColor = (global::UnityEditor.VFX.Block.AttributeCompositionMode)0;
    }
}
