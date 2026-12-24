namespace UnityEditor.VFX.Block
{
    internal partial class AttributeFromCurve : global::UnityEditor.VFX.VFXBlock
    {
        public enum ColorApplicationMode { Color = 1, Alpha = 2, ColorAndAlpha = 3 }
        public enum ComputeMode { Uniform = 0, Random = 1 }
        public enum CurveSampleMode { OverLife = 0, BySpeed = 1, Random = 2, RandomUniformPerParticle = 3, Custom = 4 }
        public string attribute;
        public global::UnityEditor.VFX.Block.AttributeCompositionMode Composition = (global::UnityEditor.VFX.Block.AttributeCompositionMode)0;
        public global::UnityEditor.VFX.Block.AttributeCompositionMode AlphaComposition = (global::UnityEditor.VFX.Block.AttributeCompositionMode)0;
        public global::UnityEditor.VFX.Block.AttributeFromCurve.CurveSampleMode SampleMode = (global::UnityEditor.VFX.Block.AttributeFromCurve.CurveSampleMode)0;
        public global::UnityEditor.VFX.Block.AttributeFromCurve.ComputeMode Mode = (global::UnityEditor.VFX.Block.AttributeFromCurve.ComputeMode)1;
        public global::UnityEditor.VFX.Block.AttributeFromCurve.ColorApplicationMode ColorMode = (global::UnityEditor.VFX.Block.AttributeFromCurve.ColorApplicationMode)3;
        public global::UnityEditor.VFX.VariadicChannelOptions channels = (global::UnityEditor.VFX.VariadicChannelOptions)6;
    }
}
