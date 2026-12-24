using UnityEngine;
using UnityEngine.TerrainTools;

namespace UnityEditor.TerrainTools
{
    internal class BrushRenderUIGroupUnderCursor : IBrushRenderPreviewUnderCursor
    {
        private readonly IBrushUIGroup m_CommonUI;
        private readonly string m_ToolName;
        private readonly Texture m_BrushTexture;

        public BrushRenderUIGroupUnderCursor(IBrushUIGroup commonUI, string toolName, Texture brushTexture)
        {
            m_CommonUI = commonUI;
            m_ToolName = toolName;
            m_BrushTexture = brushTexture;
        }

        public PaintContext AcquireHeightmap(bool writable, Rect boundsInTerrainSpace, int extraBorderPixels = 0)
        {
            Terrain t = m_CommonUI?.terrainUnderCursor;
            if (t == null) return null;
            return TerrainPaintUtility.BeginPaintHeightmap(t, boundsInTerrainSpace, extraBorderPixels);
        }

        public PaintContext AcquireNormalmap(bool writable, Rect boundsInTerrainSpace, int extraBorderPixels = 0)
        {
            Terrain t = m_CommonUI?.terrainUnderCursor;
            if (t == null) return null;
            return TerrainPaintUtility.CollectNormals(t, boundsInTerrainSpace, extraBorderPixels);
        }

        public PaintContext AcquireTexture(bool writable, Rect boundsInTerrainSpace, TerrainLayer layer, int extraBorderPixels = 0)
        {
            Terrain t = m_CommonUI?.terrainUnderCursor;
            if (t == null) return null;
            return TerrainPaintUtility.BeginPaintTexture(t, boundsInTerrainSpace, layer, extraBorderPixels);
        }

        public PaintContext AquireHolesTexture(bool writable, Rect boundsInTerrainSpace, int extraBorderPixels = 0)
        {
            Terrain t = m_CommonUI?.terrainUnderCursor;
            if (t == null) return null;
            return TerrainPaintUtility.BeginPaintHoles(t, boundsInTerrainSpace, extraBorderPixels);
        }

        public bool CalculateBrushTransform(out BrushTransform brushTransform)
        {
            Terrain t = m_CommonUI?.terrainUnderCursor;
            if (t == null || t.terrainData == null)
            {
                brushTransform = default;
                return false;
            }
            brushTransform = TerrainPaintUtility.CalculateBrushTransform(t, m_CommonUI.raycastHitUnderCursor.textureCoord, m_CommonUI.brushSize, m_CommonUI.brushRotation);
            return true;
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
