// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    [global::System.Serializable]
    public partial class RenderPipelineGlobalSettingsEndNameEditAction : global::UnityEditor.ProjectWindowCallback.EndNameEditAction
    {
        public RenderPipelineGlobalSettingsEndNameEditAction() {  }
        public override void Action(int instanceId, string pathName, string resourceFile) {  }
        public static void CreateNew<TRenderPipeline, TGlobalSettings>(bool usePathFromCurrentSettings = false, bool updateAssetOnGraphicsSettings = false) where TRenderPipeline : global::UnityEngine.Rendering.RenderPipeline where TGlobalSettings : global::UnityEngine.Rendering.RenderPipelineGlobalSettings {  }
    }
}
