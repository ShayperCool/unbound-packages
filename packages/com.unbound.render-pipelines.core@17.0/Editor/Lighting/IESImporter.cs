// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    [global::System.Serializable]
    public partial class IESImporter : global::UnityEditor.AssetImporters.ScriptedImporter
    {
        public global::UnityEditor.Rendering.IESEngine engine;
        public global::UnityEditor.Rendering.IESMetaData iesMetaData;
        public static event global::System.Action<global::UnityEditor.AssetImporters.AssetImportContext, string, bool, string, float, global::UnityEngine.Light, global::UnityEngine.Texture> createRenderPipelinePrefabLight;
        public IESImporter() {  }
        public override void OnImportAsset(global::UnityEditor.AssetImporters.AssetImportContext ctx) {  }
    }
}
