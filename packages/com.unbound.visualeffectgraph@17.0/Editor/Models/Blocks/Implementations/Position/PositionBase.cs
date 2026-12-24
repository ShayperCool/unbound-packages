namespace UnityEditor.VFX.Block
{
    internal partial class PositionBase : global::UnityEditor.VFX.VFXBlock
    {
        public enum HeightMode { Base = 0, Volume = 1 }
        public enum Orientation { None = 0, Axes = 1 }
        public enum PositionMode { Surface = 0, Volume = 1, ThicknessAbsolute = 2, ThicknessRelative = 3 }
        public enum SpawnMode { Random = 0, Custom = 1 }
        public global::UnityEditor.VFX.Block.AttributeCompositionMode compositionPosition = (global::UnityEditor.VFX.Block.AttributeCompositionMode)0;
        public global::UnityEditor.VFX.Block.AttributeCompositionMode compositionAxes = (global::UnityEditor.VFX.Block.AttributeCompositionMode)0;
        public global::UnityEditor.VFX.Block.AttributeCompositionMode compositionDirection = (global::UnityEditor.VFX.Block.AttributeCompositionMode)0;
        public global::UnityEditor.VFX.Block.PositionBase.PositionMode positionMode;
        public global::UnityEditor.VFX.Block.PositionBase.SpawnMode spawnMode;
    }
}
