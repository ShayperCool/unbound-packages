using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.TerrainTools;

namespace UnityEditor.TerrainTools
{
    internal class DetailScatterToolOvl : TerrainToolsPaintTool<DetailScatterToolOvl>
    {
        public override bool HasBrushFilters => true;
        public override string GetName() => "Paint Details";
        public override string GetDescription() => "Scatters detail prototypes across terrain using brush masks.";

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

            TerrainData td = terrain.terrainData;
            if (td.detailPrototypes == null || td.detailPrototypes.Length == 0 || td.detailWidth <= 0 || td.detailHeight <= 0)
                return false;

            IBrushUIGroup ui = EnsureCommonUI();
            ui.OnPaint(terrain, editContext);
            if (!ui.allowPaint)
                return false;

            Material mat = TerrainToolMaterialCache.Get("Hidden/TerrainEngine/DetailScatter");
            if (mat == null)
                return false;

            BrushTransform xform = TerrainPaintUtility.CalculateBrushTransform(terrain, editContext.uv, editContext.brushSize, ui.brushRotation);
            Vector3 terrainSize = td.size;
            Vector2 scaleU = terrainSize.x * xform.targetX;
            Vector2 scaleV = terrainSize.z * xform.targetY;
            Vector2 offset = xform.targetOrigin;

            Texture2D srcDensity = DetailUtility.GetDensityMapTexture(td, 0);
            PaintContext heightCtx = null;
            RTHandle dstRT = null;
            RTHandle filterRT = null;
            try
            {
                dstRT = RTUtils.GetTempHandle(td.detailWidth, td.detailHeight, 0, GraphicsFormat.R8G8B8A8_UNorm);
                if (ui.hasEnabledFilters)
                {
                    heightCtx = TerrainPaintUtility.BeginPaintHeightmap(terrain, xform.GetBrushXYBounds(), 1);
                    if (heightCtx != null && heightCtx.sourceRenderTexture != null)
                    {
                        filterRT = RTUtils.GetTempHandle(heightCtx.sourceRenderTexture.width, heightCtx.sourceRenderTexture.height, 0, FilterUtility.defaultFormat);
                        ui.GenerateBrushMask(terrain, heightCtx.sourceRenderTexture, filterRT.RT);
                        float fOrigX = terrainSize.x > 1e-4f ? ((heightCtx.pixelRect.xMin - 0.5f) * heightCtx.pixelSize.x) / terrainSize.x : 0f;
                        float fOrigZ = terrainSize.z > 1e-4f ? ((heightCtx.pixelRect.yMin - 0.5f) * heightCtx.pixelSize.y) / terrainSize.z : 0f;
                        float fSizeX = terrainSize.x > 1e-4f ? (heightCtx.pixelRect.width * heightCtx.pixelSize.x) / terrainSize.x : 1f;
                        float fSizeZ = terrainSize.z > 1e-4f ? (heightCtx.pixelRect.height * heightCtx.pixelSize.y) / terrainSize.z : 1f;
                        mat.SetVector("_DetailUVToFilterUV", new Vector4(
                            fSizeX > 1e-6f ? 1f / fSizeX : 1f,
                            fSizeZ > 1e-6f ? 1f / fSizeZ : 1f,
                            fOrigX,
                            fOrigZ));
                        mat.SetTexture("_FilterTex", filterRT.RT);
                        Utility.SetMaterialKeyword(mat, FilterUtility.filterPreviewKeyword, true);
                    }
                    else
                    {
                        mat.SetTexture("_FilterTex", Texture2D.whiteTexture);
                        Utility.SetMaterialKeyword(mat, FilterUtility.filterPreviewKeyword, false);
                    }
                }
                else
                {
                    mat.SetTexture("_FilterTex", Texture2D.whiteTexture);
                    Utility.SetMaterialKeyword(mat, FilterUtility.filterPreviewKeyword, false);
                }

                mat.SetVector("_PCUVToBrushUVScales", new Vector4(scaleU.x, scaleU.y, scaleV.x, scaleV.y));
                mat.SetVector("_PCUVToBrushUVOffset", new Vector4(offset.x, offset.y, 0f, 0f));
                mat.SetTexture("_BrushTex", editContext.brushTexture != null ? editContext.brushTexture : Texture2D.whiteTexture);
                mat.SetVector("_BrushParams", new Vector4(editContext.brushStrength * (ui.InvertStrength ? -1f : 1f), 0f, 0f, 0f));
                Graphics.Blit(srcDensity, dstRT.RT, mat, 0);
                DetailUtility.SetDensityMap(td, dstRT.RT, 0);
                return true;
            }
            finally
            {
                if (filterRT != null) RTUtils.Release(filterRT);
                if (dstRT != null) RTUtils.Release(dstRT);
                if (heightCtx != null) TerrainPaintUtility.ReleaseContextResources(heightCtx);
                if (srcDensity != null) UnityEngine.Object.DestroyImmediate(srcDensity);
            }
        }
    }
}
