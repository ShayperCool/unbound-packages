// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public static partial class ShaderStrippingWatcher
    {
        public static event global::UnityEditor.Rendering.ShaderStrippingWatcher.OnShaderStrippedCallbackHandler<global::UnityEngine.ComputeShader, string> computeShaderProcessed;
        public static event global::UnityEditor.Rendering.ShaderStrippingWatcher.OnShaderStrippedCallbackHandler<global::UnityEngine.Shader, global::UnityEditor.Rendering.ShaderSnippetData> shaderProcessed;
        public delegate void OnShaderStrippedCallbackHandler<TShader, TShaderVariant>(TShader shader, TShaderVariant shaderVariant, uint variantsOut, double stripTimeMs) where TShader : global::UnityEngine.Object;
    }
}
