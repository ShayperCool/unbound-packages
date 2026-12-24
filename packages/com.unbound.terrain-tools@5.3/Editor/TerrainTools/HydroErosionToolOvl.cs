using UnityEditor.TerrainTools.Erosion;
using UnityEngine;
using UnityEngine.TerrainTools;

namespace UnityEditor.TerrainTools
{
    internal class HydroErosionToolOvl : TerrainToolsPaintTool<HydroErosionToolOvl>
    {
        private readonly HydraulicEroder m_Eroder = new HydraulicEroder();

        public override bool HasBrushFilters => true;
        public override string GetName() => "Erosion/Hydraulic";
        public override string GetDescription() => "Simulates shallow-water hydraulic erosion on terrain.";

        public override void OnEnable() => EnsureCommonUI();
        public override void OnEnterToolMode() => EnsureCommonUI().OnEnterToolMode();
        public override void OnExitToolMode() => EnsureCommonUI().OnExitToolMode();
        public override void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext) => EnsureCommonUI().OnInspectorGUI(terrain, editContext);
        public override void OnSceneGUI(Terrain terrain, IOnSceneGUI editContext) => EnsureCommonUI().OnSceneGUI(terrain, editContext);
        public override void OnRenderBrushPreview(Terrain terrain, IOnSceneGUI editContext) => RenderDefaultPreview(terrain, editContext);

        public override bool OnPaint(Terrain terrain, IOnPaint editContext)
        {
            if (terrain == null || terrain.terrainData == null || editContext == null)
                return false;

            IBrushUIGroup ui = EnsureCommonUI();
            ui.OnPaint(terrain, editContext);
            if (!ui.allowPaint)
                return false;

            BrushTransform xform = TerrainPaintUtility.CalculateBrushTransform(terrain, editContext.uv, editContext.brushSize, ui.brushRotation);
            Rect bounds = xform.GetBrushXYBounds();
            PaintContext ctx = TerrainPaintUtility.BeginPaintHeightmap(terrain, bounds, 1);
            try
            {
                m_Eroder.inputHeightmap = ctx.sourceRenderTexture;
                m_Eroder.outputHeightmap = ctx.destinationRenderTexture;
                m_Eroder.ErodeHeightmap(terrain.terrainData.size, bounds, ctx.pixelSize, ui.InvertStrength);
                TerrainPaintUtility.EndPaintHeightmap(ctx, "Terrain Paint - Erosion/Hydraulic");
                return true;
            }
            finally
            {
                m_Eroder.inputHeightmap = null;
                m_Eroder.outputHeightmap = null;
            }
        }
    }
}
