using UnityEngine;
using UnityEngine.TerrainTools;

namespace UnityEditor.TerrainTools
{
    internal class PaintHolesToolOvl : TerrainToolsPaintTool<PaintHolesToolOvl>
    {
        public override bool HasBrushFilters => true;
        public override string GetName() => "Paint Holes";
        public override string GetDescription() => "Paints or erases terrain holes with brush mask filters.";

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

            Material mat = Utility.GetPaintHeightMaterial();
            if (mat == null)
                return false;

            BrushTransform xform = TerrainPaintUtility.CalculateBrushTransform(terrain, editContext.uv, editContext.brushSize, ui.brushRotation);
            Rect bounds = xform.GetBrushXYBounds();
            PaintContext ctx = TerrainPaintUtility.BeginPaintHoles(terrain, bounds, 1);
            if (ctx == null)
                return false;

            PaintContext heightCtx = null;
            RTHandle filterRT = null;
            try
            {
                if (ui.hasEnabledFilters)
                {
                    heightCtx = TerrainPaintUtility.BeginPaintHeightmap(terrain, bounds, 1);
                    filterRT = RTUtils.GetTempHandle(ctx.sourceRenderTexture.width, ctx.sourceRenderTexture.height, 0, FilterUtility.defaultFormat);
                    ui.GenerateBrushMask(terrain, heightCtx != null ? heightCtx.sourceRenderTexture : null, filterRT.RT);
                    mat.SetTexture("_FilterTex", filterRT.RT);
                    Utility.SetMaterialKeyword(mat, FilterUtility.filterPreviewKeyword, true);
                }
                else
                {
                    mat.SetTexture("_FilterTex", Texture2D.whiteTexture);
                    Utility.SetMaterialKeyword(mat, FilterUtility.filterPreviewKeyword, false);
                }

                Utility.SetupMaterialForPainting(ctx, xform, mat);
                mat.SetTexture("_BrushTex", editContext.brushTexture != null ? editContext.brushTexture : Texture2D.whiteTexture);
                mat.SetVector("_BrushParams", new Vector4(editContext.brushStrength, ui.InvertStrength ? 1f : 0f, 0f, 0f));
                Graphics.Blit(ctx.sourceRenderTexture, ctx.destinationRenderTexture, mat, 5);
                TerrainPaintUtility.EndPaintHoles(ctx, "Terrain Paint - Holes");
                return true;
            }
            finally
            {
                if (filterRT != null) RTUtils.Release(filterRT);
                if (heightCtx != null) TerrainPaintUtility.ReleaseContextResources(heightCtx);
            }
        }
    }
}
