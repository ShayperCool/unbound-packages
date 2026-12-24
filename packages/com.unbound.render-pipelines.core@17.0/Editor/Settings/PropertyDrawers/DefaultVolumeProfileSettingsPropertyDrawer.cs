// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public abstract partial class DefaultVolumeProfileSettingsPropertyDrawer : global::UnityEditor.PropertyDrawer
    {
        protected const int k_DefaultVolumeLabelWidth = 260;
        protected global::UnityEditor.Rendering.EditorPrefBool m_DefaultVolumeProfileFoldoutExpanded;
        protected global::UnityEngine.UIElements.VisualElement m_EditorContainer;
        protected global::UnityEditor.SerializedObject m_SettingsSerializedObject;
        protected global::UnityEditor.SerializedProperty m_VolumeProfileSerializedProperty;
        protected abstract global::UnityEngine.GUIContent volumeInfoBoxLabel { get; }
        protected abstract global::UnityEngine.UIElements.VisualElement CreateAssetFieldUI();
        protected void CreateDefaultVolumeProfileEditor() {  }
        protected virtual global::UnityEngine.UIElements.VisualElement CreateHeader() { return default; }
        public override global::UnityEngine.UIElements.VisualElement CreatePropertyGUI(global::UnityEditor.SerializedProperty property) { return default; }
        protected void DestroyDefaultVolumeProfileEditor() {  }
        public abstract partial class DefaultVolumeProfileSettingsContextMenu2<TSetting, TRenderPipeline> : global::UnityEditor.Rendering.IRenderPipelineGraphicsSettingsContextMenu2<TSetting> where TSetting : class, global::UnityEngine.Rendering.IDefaultVolumeProfileSettings where TRenderPipeline : global::UnityEngine.Rendering.RenderPipeline
        {
            protected abstract string defaultVolumeProfilePath { get; }
            void UnityEditor.Rendering.IRenderPipelineGraphicsSettingsContextMenu2<TSetting>.PopulateContextMenu(TSetting setting, global::UnityEditor.SerializedProperty _, ref global::UnityEditor.GenericMenu menu) {  }
        }
        [global::System.Obsolete("Use DefaultVolumeProfileSettingsPropertyDrawer<T>.DefaultVolumeProfileSettingsContextMenu2<TSetting, TRenderPipeline> instead #from(6000.0)", false)]
        public abstract partial class DefaultVolumeProfileSettingsContextMenu<TSetting, TRenderPipeline> : global::UnityEditor.Rendering.IRenderPipelineGraphicsSettingsContextMenu<TSetting> where TSetting : class, global::UnityEngine.Rendering.IDefaultVolumeProfileSettings where TRenderPipeline : global::UnityEngine.Rendering.RenderPipeline
        {
            protected abstract string defaultVolumeProfilePath { get; }
            void UnityEditor.Rendering.IRenderPipelineGraphicsSettingsContextMenu<TSetting>.PopulateContextMenu(TSetting setting, global::UnityEditor.PropertyDrawer property, ref global::UnityEditor.GenericMenu menu) {  }
        }
    }
}
