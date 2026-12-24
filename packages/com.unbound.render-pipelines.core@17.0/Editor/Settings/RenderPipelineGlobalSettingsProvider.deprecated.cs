// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    [global::System.Obsolete("This is obsolete. GlobalSettingsAsset content are transformed in IRenderPipelineGraphicsSettings and they are directly embedded in Projectsettings > Graphics #from(2023.3)", false)]
    public abstract partial class RenderPipelineGlobalSettingsProvider<TRenderPipeline, TGlobalSettings> : global::UnityEditor.SettingsProvider where TRenderPipeline : global::UnityEngine.Rendering.RenderPipeline where TGlobalSettings : global::UnityEngine.Rendering.RenderPipelineGlobalSettings
    {
        public RenderPipelineGlobalSettingsProvider(string v) : base(string.Empty, global::UnityEditor.SettingsScope.Project) {  }
        protected virtual void Clone(global::UnityEngine.Rendering.RenderPipelineGlobalSettings source, bool activateAsset) {  }
        protected virtual void Create(bool useProjectSettingsFolder, bool activateAsset) {  }
        protected abstract void Ensure();
        public override void OnActivate(string searchContext, global::UnityEngine.UIElements.VisualElement rootElement) {  }
        public override void OnDeactivate() {  }
        public override void OnGUI(string searchContext) {  }
        public override void OnTitleBarGUI() {  }
    }
}
