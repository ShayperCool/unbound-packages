// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public sealed partial class ShaderDebugPrintManager
    {
        private static readonly ShaderDebugPrintManager s_Instance = new ShaderDebugPrintManager();
        public static global::UnityEngine.Rendering.ShaderDebugPrintManager instance => s_Instance;
        public global::System.Action<string> outputAction { set { } }
        public string outputLine => string.Empty;
        public void DefaultOutput(string line) {  }
        public void EndFrame() {  }
        public void PrintImmediate() {  }
        public void SetShaderDebugPrintBindings(global::UnityEngine.Rendering.CommandBuffer cmd) {  }
        public void SetShaderDebugPrintInputConstants(global::UnityEngine.Rendering.CommandBuffer cmd, global::UnityEngine.Rendering.ShaderDebugPrintInput input) {  }
    }
}
