using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TerrainTools;

namespace UnityEditor.TerrainTools
{
    public interface ITerrainToolPaintTool
    {
        bool HasBrushFilters => false;
    }

    internal static class TerrainToolMaterialCache
    {
        private static readonly Dictionary<string, Material> s_Materials = new Dictionary<string, Material>();

        public static Material Get(string shaderName)
        {
            if (string.IsNullOrEmpty(shaderName))
                return null;

            if (s_Materials.TryGetValue(shaderName, out Material cached) && cached != null)
                return cached;

            Shader shader = Shader.Find(shaderName);
            if (shader == null)
                return null;

            var mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            s_Materials[shaderName] = mat;
            return mat;
        }
    }

    public abstract class TerrainToolsPaintTool<T> : TerrainPaintToolWithOverlays<T>, ITerrainToolPaintTool
        where T : TerrainToolsPaintTool<T>
    {
        private static T s_Instance;

        public static T instance
        {
            get
            {
                if (s_Instance == null)
                {
                    s_Instance = ScriptableObject.CreateInstance<T>();
                    if (s_Instance != null)
                    {
                        s_Instance.hideFlags = HideFlags.HideAndDontSave;
                    }
                }
                return s_Instance;
            }
        }

        public IBrushUIGroup m_commonUI { get; protected set; }

        public virtual bool HasBrushFilters => false;

        protected TerrainToolsPaintTool()
        {
        }

        internal IBrushUIGroup EnsureCommonUI()
        {
            if (m_commonUI == null)
                m_commonUI = new DefaultBrushUIGroup(GetName());
            return m_commonUI;
        }

        internal bool PaintHeightWithShader(Terrain terrain, IOnPaint editContext, string shaderName, int pass, Vector4 brushParams)
        {
            if (terrain == null || terrain.terrainData == null || editContext == null)
                return false;

            IBrushUIGroup ui = EnsureCommonUI();
            ui.OnPaint(terrain, editContext);
            if (!ui.allowPaint)
                return false;

            Material mat = TerrainToolMaterialCache.Get(shaderName);
            if (mat == null)
                return false;

            BrushTransform xform = TerrainPaintUtility.CalculateBrushTransform(terrain, editContext.uv, editContext.brushSize, ui.brushRotation);
            PaintContext ctx = TerrainPaintUtility.BeginPaintHeightmap(terrain, xform.GetBrushXYBounds(), 1);
            RTHandle filterRT = null;
            try
            {
                if (ui.hasEnabledFilters)
                {
                    filterRT = RTUtils.GetTempHandle(ctx.sourceRenderTexture.width, ctx.sourceRenderTexture.height, 0, FilterUtility.defaultFormat);
                }
                Utility.GenerateAndSetFilterRT(ui, ctx.sourceRenderTexture, filterRT != null ? filterRT.RT : null, mat);
                Utility.SetupMaterialForPainting(ctx, xform, mat);
                mat.SetTexture("_BrushTex", editContext.brushTexture != null ? editContext.brushTexture : Texture2D.whiteTexture);
                mat.SetVector("_BrushParams", brushParams);
                Graphics.Blit(ctx.sourceRenderTexture, ctx.destinationRenderTexture, mat, pass);
                TerrainPaintUtility.EndPaintHeightmap(ctx, $"Terrain Paint - {GetName()}");
                return true;
            }
            finally
            {
                if (filterRT != null) RTUtils.Release(filterRT);
            }
        }

        internal void RenderDefaultPreview(Terrain terrain, IOnSceneGUI editContext)
        {
            if (terrain == null || terrain.terrainData == null || editContext == null || !editContext.hitValidTerrain)
                return;

            IBrushUIGroup ui = EnsureCommonUI();
            BrushTransform xform = TerrainPaintUtility.CalculateBrushTransform(terrain, editContext.raycastHit.textureCoord, editContext.brushSize, ui.brushRotation);
            PaintContext ctx = TerrainPaintUtility.BeginPaintHeightmap(terrain, xform.GetBrushXYBounds(), 1);
            RTHandle filterRT = null;
            try
            {
                Material previewMat = Utility.GetDefaultPreviewMaterial(ui.hasEnabledFilters);
                if (ui.hasEnabledFilters)
                {
                    filterRT = RTUtils.GetTempHandle(ctx.sourceRenderTexture.width, ctx.sourceRenderTexture.height, 0, FilterUtility.defaultFormat);
                }
                Utility.GenerateAndSetFilterRT(ui, ctx.sourceRenderTexture, filterRT != null ? filterRT.RT : null, previewMat);
                TerrainPaintUtilityEditor.DrawBrushPreview(ctx, TerrainBrushPreviewMode.SourceRenderTexture, editContext.brushTexture, xform, previewMat, 0);
            }
            finally
            {
                if (filterRT != null) RTUtils.Release(filterRT);
                TerrainPaintUtility.ReleaseContextResources(ctx);
            }
        }
    }
}
