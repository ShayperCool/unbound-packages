// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public partial class IESImporterEditor
    {
        protected global::UnityEditor.SerializedProperty m_LightAimAxisRotationProp;
        protected global::UnityEditor.PreviewRenderUtility m_PreviewRenderUtility;
        public IESImporterEditor() {  }
        public void CommonApply() {  }
        public global::UnityEngine.GUIContent CommonGetPreviewTitle() { return default; }
        public bool CommonHasPreviewGUI(global::UnityEditor.Rendering.IESImporterEditor.SetupRenderPipelinePreviewCamera setupRenderPipelinePreviewCamera, global::UnityEditor.Rendering.IESImporterEditor.SetupRenderPipelinePreviewLight setupRenderPipelinePreviewLight, global::UnityEditor.Rendering.IESImporterEditor.SetupRenderPipelinePreviewWallRenderer setupRenderPipelinePreviewWallRenderer, global::UnityEditor.Rendering.IESImporterEditor.SetupRenderPipelinePreviewFloorRenderer setupRenderPipelinePreviewFloorRenderer) { return default; }
        public void CommonOnDisable() {  }
        public void CommonOnEnable(global::UnityEditor.SerializedProperty serializedObject) {  }
        public void CommonOnInspectorGUI(global::UnityEditor.AssetImporters.ScriptedImporterEditor scriptedImporter) {  }
        public void CommonOnPreviewGUI(global::UnityEngine.Rect r, global::UnityEngine.GUIStyle background, global::UnityEditor.AssetImporters.ScriptedImporter target, global::UnityEditor.Rendering.IESImporterEditor.SetupRenderPipelinePreviewLightIntensity setupRenderPipelinePreviewLightIntensity) {  }
        public delegate void LayoutRenderPipelineUseIesMaximumIntensity();
        public delegate void SetupRenderPipelinePreviewCamera(global::UnityEngine.Camera camera);
        public delegate void SetupRenderPipelinePreviewFloorRenderer(global::UnityEngine.MeshRenderer floorRenderer);
        public delegate void SetupRenderPipelinePreviewLight(global::UnityEngine.Light light);
        public delegate void SetupRenderPipelinePreviewLightIntensity(global::UnityEngine.Light light, global::UnityEditor.SerializedProperty useIESMaximumIntensityProp, global::UnityEditor.SerializedProperty iesMaximumIntensityUnitProp, global::UnityEditor.SerializedProperty iesMaximumIntensityProp);
        public delegate void SetupRenderPipelinePreviewWallRenderer(global::UnityEngine.MeshRenderer wallRenderer);
    }
}
