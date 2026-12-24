using UnityEngine;
using UnityEngine.TerrainTools;

namespace UnityEditor.TerrainTools
{
    internal class PaintTextureToolOvl : TerrainToolsPaintTool<PaintTextureToolOvl>
    {
        [SerializeField] private TerrainPalette m_SelectedLayerPalette;
        [SerializeField] private string m_LayerName = "NewLayer";
        [SerializeField] private float m_TargetStrength = 1f;
        [SerializeField] private Terrain m_SelectedTerrain;
        [SerializeField] private bool m_ToggleAllElements = false;
        [SerializeField] private bool m_ShowMaterialEditor = false;
        [SerializeField] private bool m_ShowLayerProperties = false;
        [SerializeField] private bool m_ShowLayerInspector = true;

        public override bool HasBrushFilters => true;
        public override string GetName() => "Paint Texture";
        public override string GetDescription() => "Paints terrain texture layers using brush mask filters.";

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

            TerrainLayer[] layers = terrain.terrainData.terrainLayers;
            if (layers == null || layers.Length == 0)
                return false;

            TerrainLayer targetLayer = layers[0];
            if (!string.IsNullOrEmpty(m_LayerName))
            {
                for (int i = 0; i < layers.Length; i++)
                {
                    if (layers[i] != null && layers[i].name == m_LayerName)
                    {
                        targetLayer = layers[i];
                        break;
                    }
                }
            }
            if (targetLayer == null)
                return false;

            IBrushUIGroup ui = EnsureCommonUI();
            ui.OnPaint(terrain, editContext);
            if (!ui.allowPaint)
                return false;

            Material mat = TerrainToolMaterialCache.Get("PaintTextureAdvance");
            if (mat == null)
                return false;

            BrushTransform xform = TerrainPaintUtility.CalculateBrushTransform(terrain, editContext.uv, editContext.brushSize, ui.brushRotation);
            Rect bounds = xform.GetBrushXYBounds();
            PaintContext ctx = TerrainPaintUtility.BeginPaintTexture(terrain, bounds, targetLayer, 1);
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
                mat.SetVector("_BrushParams", new Vector4(editContext.brushStrength, m_TargetStrength, 0f, 0f));
                Graphics.Blit(ctx.sourceRenderTexture, ctx.destinationRenderTexture, mat, 0);
                TerrainPaintUtility.EndPaintTexture(ctx, "Terrain Paint - Texture");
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
