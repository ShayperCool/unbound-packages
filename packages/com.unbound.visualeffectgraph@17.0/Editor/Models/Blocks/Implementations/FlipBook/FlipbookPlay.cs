namespace UnityEditor.VFX.Block
{
    internal partial class FlipbookPlay : global::UnityEditor.VFX.VFXBlock
    {
        public enum AnimationRange { Full = 0, Custom = 1 }
        public enum CyclesMode { Single = 0, Loop = 1 }
        public enum FrameRateMode { Constant = 0, Curve = 1 }
        public enum Mode { Constant = 0, Curve = 1 }
        public global::UnityEditor.VFX.Block.FlipbookPlay.Mode mode = (global::UnityEditor.VFX.Block.FlipbookPlay.Mode)0;
        public global::UnityEditor.VFX.Block.FlipbookPlay.FrameRateMode frameRateMode = (global::UnityEditor.VFX.Block.FlipbookPlay.FrameRateMode)0;
        public global::UnityEditor.VFX.Block.FlipbookPlay.CyclesMode cyclesMode = (global::UnityEditor.VFX.Block.FlipbookPlay.CyclesMode)0;
        public bool useCustomRange = false;
        [global::UnityEngine.Serialization.FormerlySerializedAs("rangeMode")] public global::UnityEditor.VFX.Block.FlipbookPlay.AnimationRange animationRange = (global::UnityEditor.VFX.Block.FlipbookPlay.AnimationRange)0;
        public bool reverse = false;
        public bool clampBlending = false;
        public bool customCurve = false;
    }
}
