// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::System.AttributeUsage(global::System.AttributeTargets.Class | global::System.AttributeTargets.Struct | global::System.AttributeTargets.Enum)]
    public partial class GenerateHLSL : global::System.Attribute
    {
        public int constantRegister;
        public bool containsPackedFields;
        public bool generateCBuffer;
        public bool needAccessors;
        public bool needParamDebug;
        public bool needSetters;
        public bool omitStructDeclaration;
        public global::UnityEngine.Rendering.PackingRules packingRules;
        public int paramDefinesStart;
        public string sourcePath;
        public GenerateHLSL(global::UnityEngine.Rendering.PackingRules rules = (global::UnityEngine.Rendering.PackingRules)(0), bool needAccessors = true, bool needSetters = false, bool needParamDebug = false, int paramDefinesStart = 1, bool omitStructDeclaration = false, bool containsPackedFields = false, bool generateCBuffer = false, int constantRegister = -1, string sourcePath = default) {  }
    }
}
