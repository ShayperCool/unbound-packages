using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal class SlopeFlattenToolOvl : TerrainToolsPaintTool<SlopeFlattenToolOvl>
    {

        public override bool HasBrushFilters => true;
        public override string GetName() => "Effects/Slope Flatten";
        public override string GetDescription() => "Flattens terrain while preserving overall slope.";

        public override void OnEnable() => EnsureCommonUI();
        public override void OnEnterToolMode() => EnsureCommonUI().OnEnterToolMode();
        public override void OnExitToolMode() => EnsureCommonUI().OnExitToolMode();
        public override void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext) => EnsureCommonUI().OnInspectorGUI(terrain, editContext);
        public override void OnSceneGUI(Terrain terrain, IOnSceneGUI editContext) => EnsureCommonUI().OnSceneGUI(terrain, editContext);
        public override void OnRenderBrushPreview(Terrain terrain, IOnSceneGUI editContext) => RenderDefaultPreview(terrain, editContext);

        public override bool OnPaint(Terrain terrain, IOnPaint editContext)
        {
            return PaintHeightWithShader(terrain, editContext, "Hidden/TerrainTools/SlopeFlatten", 0, new Vector4(editContext.brushStrength, 0f, 0f, 0f));
        }
    }
}
