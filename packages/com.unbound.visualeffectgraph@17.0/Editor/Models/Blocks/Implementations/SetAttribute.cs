namespace UnityEditor.VFX.Block
{
    internal partial class SetAttribute : global::UnityEditor.VFX.VFXBlock
    {
        public enum ValueSource { Slot = 0, Source = 1 }
        public string attribute;
        public global::UnityEditor.VFX.Block.AttributeCompositionMode Composition = (global::UnityEditor.VFX.Block.AttributeCompositionMode)0;
        public global::UnityEditor.VFX.Block.SetAttribute.ValueSource Source = (global::UnityEditor.VFX.Block.SetAttribute.ValueSource)0;
        public global::UnityEditor.VFX.Block.RandomMode Random = (global::UnityEditor.VFX.Block.RandomMode)0;
        public global::UnityEditor.VFX.VariadicChannelOptions channels = (global::UnityEditor.VFX.VariadicChannelOptions)6;
    }
}
