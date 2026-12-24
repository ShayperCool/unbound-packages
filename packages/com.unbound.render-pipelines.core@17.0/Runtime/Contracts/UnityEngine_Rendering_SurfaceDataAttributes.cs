// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::System.AttributeUsage(global::System.AttributeTargets.Field)]
    public partial class SurfaceDataAttributes : global::System.Attribute
    {
        public bool checkIsNormalized;
        public string[] displayNames;
        public bool isDirection;
        public global::UnityEngine.Rendering.FieldPrecision precision;
        public string preprocessor;
        public bool sRGBDisplay;
        public SurfaceDataAttributes(string displayName = "", bool isDirection = false, bool sRGBDisplay = false, global::UnityEngine.Rendering.FieldPrecision precision = (global::UnityEngine.Rendering.FieldPrecision)(2), bool checkIsNormalized = false, string preprocessor = "") {  }
        public SurfaceDataAttributes(string[] displayNames, bool isDirection = false, bool sRGBDisplay = false, global::UnityEngine.Rendering.FieldPrecision precision = (global::UnityEngine.Rendering.FieldPrecision)(2), bool checkIsNormalized = false, string preprocessor = "") {  }
    }
}
