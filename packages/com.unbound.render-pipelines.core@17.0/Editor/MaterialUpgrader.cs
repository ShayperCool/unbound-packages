// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public partial class MaterialUpgrader
    {
        public MaterialUpgrader() {  }
        public string NewShaderPath { get => default; }
        public virtual void Convert(global::UnityEngine.Material srcMaterial, global::UnityEngine.Material dstMaterial) {  }
        public global::System.Collections.Generic.IReadOnlyDictionary<string, string> GetPropertyRenameMap(global::UnityEditor.Rendering.MaterialUpgrader.MaterialPropertyType type) { return default; }
        public static bool ProjectFolderContainsNonBuiltinMaterials(global::System.Collections.Generic.List<global::UnityEditor.Rendering.MaterialUpgrader> upgraders) { return default; }
        public void RemoveTexture(string name) {  }
        public void RenameColor(string oldName, string newName) {  }
        public void RenameFloat(string oldName, string newName) {  }
        protected void RenameFloat(string oldName, string newName, global::System.Func<float, bool> condition) {  }
        public void RenameKeywordToFloat(string oldName, string newName, float setVal, float unsetVal) {  }
        public void RenameShader(string oldName, string newName, global::UnityEditor.Rendering.MaterialUpgrader.MaterialFinalizer finalizer = default) {  }
        public void RenameTexture(string oldName, string newName) {  }
        public void SetColor(string propertyName, global::UnityEngine.Color value) {  }
        public void SetFloat(string propertyName, float value) {  }
        public void SetTexture(string propertyName, global::UnityEngine.Texture value) {  }
        public static void UpgradeProjectFolder(global::System.Collections.Generic.List<global::UnityEditor.Rendering.MaterialUpgrader> upgraders, global::System.Collections.Generic.HashSet<string> shaderNamesToIgnore, string progressBarName, global::UnityEditor.Rendering.MaterialUpgrader.UpgradeFlags flags = (global::UnityEditor.Rendering.MaterialUpgrader.UpgradeFlags)(0)) {  }
        public static void UpgradeProjectFolder(global::System.Collections.Generic.List<global::UnityEditor.Rendering.MaterialUpgrader> upgraders, string progressBarName, global::UnityEditor.Rendering.MaterialUpgrader.UpgradeFlags flags = (global::UnityEditor.Rendering.MaterialUpgrader.UpgradeFlags)(0)) {  }
        public static void UpgradeSelection(global::System.Collections.Generic.List<global::UnityEditor.Rendering.MaterialUpgrader> upgraders, global::System.Collections.Generic.HashSet<string> shaderNamesToIgnore, string progressBarName, global::UnityEditor.Rendering.MaterialUpgrader.UpgradeFlags flags = (global::UnityEditor.Rendering.MaterialUpgrader.UpgradeFlags)(0)) {  }
        public static void UpgradeSelection(global::System.Collections.Generic.List<global::UnityEditor.Rendering.MaterialUpgrader> upgraders, string progressBarName, global::UnityEditor.Rendering.MaterialUpgrader.UpgradeFlags flags = (global::UnityEditor.Rendering.MaterialUpgrader.UpgradeFlags)(0)) {  }
        public static void Upgrade(global::UnityEngine.Material material, global::System.Collections.Generic.List<global::UnityEditor.Rendering.MaterialUpgrader> upgraders, global::UnityEditor.Rendering.MaterialUpgrader.UpgradeFlags flags) {  }
        public static bool Upgrade(global::UnityEngine.Material material, global::System.Collections.Generic.List<global::UnityEditor.Rendering.MaterialUpgrader> upgraders, global::UnityEditor.Rendering.MaterialUpgrader.UpgradeFlags flags, ref string message) { return default; }
        public static void Upgrade(global::UnityEngine.Material material, global::UnityEditor.Rendering.MaterialUpgrader upgrader, global::UnityEditor.Rendering.MaterialUpgrader.UpgradeFlags flags) {  }
        public void Upgrade(global::UnityEngine.Material material, global::UnityEditor.Rendering.MaterialUpgrader.UpgradeFlags flags) {  }
        public delegate void MaterialFinalizer(global::UnityEngine.Material mat);
        public enum MaterialPropertyType
        {
            Texture = 0,
            Float = 1,
            Color = 2,
        }
        [global::System.Flags]
        public enum UpgradeFlags
        {
            None = 0,
            LogErrorOnNonExistingProperty = 1,
            CleanupNonUpgradedProperties = 2,
            LogMessageWhenNoUpgraderFound = 4,
        }
    }
}
