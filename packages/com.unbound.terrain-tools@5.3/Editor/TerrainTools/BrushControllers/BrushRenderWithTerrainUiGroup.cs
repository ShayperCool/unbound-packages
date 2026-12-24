using UnityEngine;
using UnityEngine.TerrainTools;

namespace UnityEditor.TerrainTools
{
    internal class BrushRenderPreviewWithTerrainUiGroup : IBrushRenderPreviewWithTerrain
    {
        private readonly IBrushUIGroup m_CommonUI;
        private readonly string m_ToolName;
        private readonly Texture m_BrushTexture;

        public BrushRenderPreviewWithTerrainUiGroup(IBrushUIGroup commonUI, string toolName, Texture brushTexture)
        {
            m_CommonUI = commonUI;
            m_ToolName = toolName;
            m_BrushTexture = brushTexture;
        }

        public PaintContext AcquireHeightmap(bool writable, Terrain terrain, Rect boundsInTerrainSpace, int extraBorderPixels = 0)
        {
            return terrain != null ? TerrainPaintUtility.BeginPaintHeightmap(terrain, boundsInTerrainSpace, extraBorderPixels) : null;
        }

        public PaintContext AcquireHolesTexture(bool writable, Terrain terrain, Rect boundsInTerrainSpace, int extraBorderPixels = 0)
        {
            return terrain != null ? TerrainPaintUtility.BeginPaintHoles(terrain, boundsInTerrainSpace, extraBorderPixels) : null;
        }

        public PaintContext AcquireNormalmap(bool writable, Terrain terrain, Rect boundsInTerrainSpace, int extraBorderPixels = 0)
        {
            return terrain != null ? TerrainPaintUtility.CollectNormals(terrain, boundsInTerrainSpace, extraBorderPixels) : null;
        }

        public PaintContext AcquireTexture(bool writable, Terrain terrain, Rect boundsInTerrainSpace, TerrainLayer layer, int extraBorderPixels = 0)
        {
            return terrain != null ? TerrainPaintUtility.BeginPaintTexture(terrain, boundsInTerrainSpace, layer, extraBorderPixels) : null;
        }

        public bool CalculateBrushTransform(Terrain terrain, Vector2 uv, float size, float rotation, out BrushTransform brushTransform)
        {
            if (terrain == null || terrain.terrainData == null)
            {
                brushTransform = default;
                return false;
            }
            brushTransform = TerrainPaintUtility.CalculateBrushTransform(terrain, uv, size, rotation);
            return true;
        }

        public bool CalculateBrushTransform(Terrain terrain, Vector2 uv, float size, out BrushTransform brushTransform)
        {
            return CalculateBrushTransform(terrain, uv, size, m_CommonUI != null ? m_CommonUI.brushRotation : 0f, out brushTransform);
        }

        public bool CalculateBrushTransform(Terrain terrain, Vector2 uv, out BrushTransform brushTransform)
        {
            return CalculateBrushTransform(terrain, uv, m_CommonUI != null ? m_CommonUI.brushSize : 10f, m_CommonUI != null ? m_CommonUI.brushRotation : 0f, out brushTransform);
        }

        public void Release(PaintContext paintContext)
        {
            if (paintContext != null)
                TerrainPaintUtility.ReleaseContextResources(paintContext);
        }

        public void RenderBrush(PaintContext paintContext, Material material, int pass)
        {
            if (paintContext == null || material == null) return;
            using (new ActiveRenderTextureScope(paintContext.destinationRenderTexture))
            {
                Graphics.Blit(paintContext.sourceRenderTexture, paintContext.destinationRenderTexture, material, pass);
            }
        }

        public void SetupTerrainToolMaterialProperties(PaintContext paintContext, BrushTransform brushTransform, Material material)
        {
            Utility.SetupMaterialForPainting(paintContext, brushTransform, material);
        }

        public void RenderBrushPreview(PaintContext paintContext, TerrainBrushPreviewMode previewTexture, BrushTransform brushTransform, Material material, int pass)
        {
            if (paintContext == null || material == null) return;
            TerrainPaintUtilityEditor.DrawBrushPreview(paintContext, previewTexture, m_BrushTexture, brushTransform, material, pass);
        }

        public void Dispose() { }
    }
}
