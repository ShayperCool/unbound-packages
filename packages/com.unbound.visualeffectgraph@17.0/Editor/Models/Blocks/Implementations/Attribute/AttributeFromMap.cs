namespace UnityEditor.VFX.Block
{
    internal partial class AttributeFromMap : global::UnityEditor.VFX.VFXBlock
    {
        public enum AttributeMapSampleMode { Default = 0 }
        public string attribute;
        public global::UnityEditor.VFX.Block.AttributeCompositionMode Composition = (global::UnityEditor.VFX.Block.AttributeCompositionMode)0;
        public global::UnityEditor.VFX.Block.AttributeFromMap.AttributeMapSampleMode SampleMode = (global::UnityEditor.VFX.Block.AttributeFromMap.AttributeMapSampleMode)6;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXOperatorUtility.SequentialAddressingMode mode = (global::UnityEditor.VFX.VFXOperatorUtility.SequentialAddressingMode)0;
        public global::UnityEditor.VFX.VariadicChannelOptions channels = (global::UnityEditor.VFX.VariadicChannelOptions)6;
        [global::UnityEngine.SerializeField] private bool usePointCount = false;
    }
}
