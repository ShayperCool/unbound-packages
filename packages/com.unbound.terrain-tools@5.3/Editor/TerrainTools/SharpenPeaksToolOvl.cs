using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal class SharpenPeaksToolOvl : TerrainToolsPaintTool<SharpenPeaksToolOvl>
    {
        [SerializeField] private float m_ErosionStrength = 16f;
        [SerializeField] private float m_MixStrength = 0.7f;

        public override bool HasBrushFilters => true;
        public override string GetName() => "Effects/Sharpen Peaks";
        public override string GetDescription() => "Sharpens terrain ridges and peaks.";

        public override void OnEnable() => EnsureCommonUI();
        public override void OnEnterToolMode() => EnsureCommonUI().OnEnterToolMode();
        public override void OnExitToolMode() => EnsureCommonUI().OnExitToolMode();
        public override void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext) => EnsureCommonUI().OnInspectorGUI(terrain, editContext);
        public override void OnSceneGUI(Terrain terrain, IOnSceneGUI editContext) => EnsureCommonUI().OnSceneGUI(terrain, editContext);
        public override void OnRenderBrushPreview(Terrain terrain, IOnSceneGUI editContext) => RenderDefaultPreview(terrain, editContext);

        public override bool OnPaint(Terrain terrain, IOnPaint editContext)
        {
            return PaintHeightWithShader(terrain, editContext, "Hidden/TerrainTools/SharpenPeaks", 0, new Vector4(editContext.brushStrength * m_MixStrength, m_ErosionStrength, 0f, 0f));
        }
    }
}
