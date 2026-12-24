using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal class ContrastToolOvl : TerrainToolsPaintTool<ContrastToolOvl>
    {
        [SerializeField] private float m_FeatureSize = 25f;

        public override bool HasBrushFilters => true;
        public override string GetName() => "Effects/Contrast";
        public override string GetDescription() => "Increases or decreases local terrain height contrast.";

        public override void OnEnable() => EnsureCommonUI();
        public override void OnEnterToolMode() => EnsureCommonUI().OnEnterToolMode();
        public override void OnExitToolMode() => EnsureCommonUI().OnExitToolMode();
        public override void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext) => EnsureCommonUI().OnInspectorGUI(terrain, editContext);
        public override void OnSceneGUI(Terrain terrain, IOnSceneGUI editContext) => EnsureCommonUI().OnSceneGUI(terrain, editContext);
        public override void OnRenderBrushPreview(Terrain terrain, IOnSceneGUI editContext) => RenderDefaultPreview(terrain, editContext);

        public override bool OnPaint(Terrain terrain, IOnPaint editContext)
        {
            return PaintHeightWithShader(terrain, editContext, "Hidden/TerrainTools/ContrastTool", 0, new Vector4(editContext.brushStrength, m_FeatureSize, 0f, 0f));
        }
    }
}
