// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::System.AttributeUsage(global::System.AttributeTargets.Field, AllowMultiple = true)]
    public partial class PackingAttribute : global::System.Attribute
    {
        public bool checkIsNormalized;
        public string[] displayNames;
        public bool isDirection;
        public int offsetInSource;
        public global::UnityEngine.Rendering.FieldPacking packingScheme;
        public string preprocessor;
        public float[] range;
        public bool sRGBDisplay;
        public int sizeInBits;
        public PackingAttribute(string displayName = "", global::UnityEngine.Rendering.FieldPacking packingScheme = (global::UnityEngine.Rendering.FieldPacking)(0), int bitSize = 0, int offsetInSource = 0, float minValue = 0.0f, float maxValue = 1.0f, bool isDirection = false, bool sRGBDisplay = false, bool checkIsNormalized = false, string preprocessor = "") {  }
        public PackingAttribute(string[] displayNames, global::UnityEngine.Rendering.FieldPacking packingScheme = (global::UnityEngine.Rendering.FieldPacking)(0), int bitSize = 32, int offsetInSource = 0, float minValue = 0.0f, float maxValue = 1.0f, bool isDirection = false, bool sRGBDisplay = false, bool checkIsNormalized = false, string preprocessor = "") {  }
    }
}
