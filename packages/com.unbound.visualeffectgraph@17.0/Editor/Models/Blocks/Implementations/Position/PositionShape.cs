namespace UnityEditor.VFX.Block
{
    internal partial class PositionShape : global::UnityEditor.VFX.Block.PositionBase
    {
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.Block.PositionShapeBase.Type shape = (global::UnityEditor.VFX.Block.PositionShapeBase.Type)0;
        public global::UnityEditor.VFX.Block.PositionBase.HeightMode heightMode = (global::UnityEditor.VFX.Block.PositionBase.HeightMode)1;
        [global::UnityEngine.SerializeField] public global::UnityEditor.VFX.Block.PositionBase.Orientation applyOrientation = (global::UnityEditor.VFX.Block.PositionBase.Orientation)1;
        public bool killOutliers = false;
        public uint projectionSteps = 2u;
    }
}
