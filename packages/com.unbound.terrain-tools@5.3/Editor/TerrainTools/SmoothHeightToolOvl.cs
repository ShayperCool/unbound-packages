using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal class SmoothHeightToolOvl : TerrainToolsPaintTool<SmoothHeightToolOvl>
    {
        [SerializeField] private float m_direction = 0f;
        [SerializeField] private int m_KernelSize = 1;

        public override bool HasBrushFilters => true;
        public override string GetName() => "Smooth Height";
        public override string GetDescription() => "Smooths terrain heightmap with separable Gaussian blur.";

        public override void OnEnable() => EnsureCommonUI();
        public override void OnEnterToolMode() => EnsureCommonUI().OnEnterToolMode();
        public override void OnExitToolMode() => EnsureCommonUI().OnExitToolMode();
        public override void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext) => EnsureCommonUI().OnInspectorGUI(terrain, editContext);
        public override void OnSceneGUI(Terrain terrain, IOnSceneGUI editContext) => EnsureCommonUI().OnSceneGUI(terrain, editContext);
        public override void OnRenderBrushPreview(Terrain terrain, IOnSceneGUI editContext) => RenderDefaultPreview(terrain, editContext);

        public override bool OnPaint(Terrain terrain, IOnPaint editContext)
        {
            return PaintHeightWithShader(terrain, editContext, "Hidden/TerrainTools/SmoothHeight", 0, new Vector4(editContext.brushStrength, m_KernelSize, m_direction, 0f));
        }
    }
}
