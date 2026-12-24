using System;
using UnityEngine;
using UnityEngine.TerrainTools;

namespace UnityEditor.TerrainTools
{
    public interface IPaintContextRender : IDisposable
    {
        void RenderBrush(PaintContext paintContext, Material material, int pass);
        void SetupTerrainToolMaterialProperties(PaintContext paintContext, BrushTransform brushTransform, Material material);
    }

    public interface IPaintContextRenderPreview : IPaintContextRender
    {
        void RenderBrushPreview(PaintContext paintContext, TerrainBrushPreviewMode previewTexture, BrushTransform brushTransform, Material material, int pass);
    }
}
