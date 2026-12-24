// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    [global::System.Serializable]
    internal partial class ShaderStrippingInfo : global::UnityEditor.Rendering.VariantCounter, global::UnityEngine.ISerializationCallbackReceiver
    {
        public string name;
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.Rendering.ShaderStrippingInfo.PipelineVariants[] pipelines;
        void UnityEngine.ISerializationCallbackReceiver.OnBeforeSerialize() { }
        void UnityEngine.ISerializationCallbackReceiver.OnAfterDeserialize() { }
        [global::System.Serializable]
        internal partial class PipelineVariants : global::UnityEditor.Rendering.VariantCounter
        {
            public string pipeline;
            public global::UnityEditor.Rendering.ShaderVariantInfo[] variants;
        }
    }
}
