using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal class PaintHeightToolOvl : TerrainToolsPaintTool<PaintHeightToolOvl>
    {

        public override bool HasBrushFilters => true;
        public override string GetName() => "Raise or Lower Terrain";
        public override string GetDescription() => "Raises or lowers terrain height with brush mask filters.";

        public override void OnEnable() => EnsureCommonUI();
        public override void OnEnterToolMode() => EnsureCommonUI().OnEnterToolMode();
        public override void OnExitToolMode() => EnsureCommonUI().OnExitToolMode();
        public override void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext) => EnsureCommonUI().OnInspectorGUI(terrain, editContext);
        public override void OnSceneGUI(Terrain terrain, IOnSceneGUI editContext) => EnsureCommonUI().OnSceneGUI(terrain, editContext);
        public override void OnRenderBrushPreview(Terrain terrain, IOnSceneGUI editContext) => RenderDefaultPreview(terrain, editContext);

        public override bool OnPaint(Terrain terrain, IOnPaint editContext)
        {
            return PaintHeightWithShader(terrain, editContext, "Hidden/TerrainEngine/PaintHeightTool", 0, new Vector4(editContext.brushStrength * (EnsureCommonUI().InvertStrength ? -0.01f : 0.01f), 0f, 0f, 0f));
        }
    }
}
