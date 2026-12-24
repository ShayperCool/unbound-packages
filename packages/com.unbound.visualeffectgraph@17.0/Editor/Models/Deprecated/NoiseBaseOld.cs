namespace UnityEditor.VFX.Operator
{
    internal partial class NoiseBaseOld : global::UnityEditor.VFX.VFXOperator
    {
        public enum CurlDimensionCount { Two = 0, Three = 1 }
        public enum DimensionCount { One = 0, Two = 1, Three = 2 }
        public enum NoiseType { Value = 0, Perlin = 1, Cellular = 2 }
        public global::UnityEditor.VFX.Operator.NoiseBaseOld.NoiseType type = (global::UnityEditor.VFX.Operator.NoiseBaseOld.NoiseType)0;
        public global::UnityEditor.VFX.Operator.NoiseBaseOld.DimensionCount dimensions = (global::UnityEditor.VFX.Operator.NoiseBaseOld.DimensionCount)1;
        public global::UnityEditor.VFX.Operator.NoiseBaseOld.CurlDimensionCount curlDimensions = (global::UnityEditor.VFX.Operator.NoiseBaseOld.CurlDimensionCount)0;
    }
}
