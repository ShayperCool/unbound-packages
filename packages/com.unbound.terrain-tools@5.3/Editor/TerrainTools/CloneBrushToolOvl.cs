using System;
using UnityEngine;
using UnityEngine.TerrainTools;

namespace UnityEditor.TerrainTools
{
    internal class CloneBrushToolOvl : TerrainToolsPaintTool<CloneBrushToolOvl>
    {
        public enum MovementBehavior { FollowOnPaint = 0, Snap = 1, Fixed = 2 }

        [Serializable]
        internal struct BrushLocationData
        {
            public Terrain terrain;
            public Vector3 pos;
        }

        [Serializable]
        internal class CloneToolSerializedProperties
        {
            public MovementBehavior m_MovementBehavior = MovementBehavior.FollowOnPaint;
            public bool m_PaintHeightmap = true;
            public bool m_PaintAlphamap = true;
            public float m_StampingOffsetFromClone = 0f;
        }

        [SerializeField] private BrushLocationData m_SnapbackLocation;

        public override bool HasBrushFilters => true;
        public override string GetName() => "Sculpt/Clone";
        public override string GetDescription() => "Clones heightmap and texture regions across terrain.";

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

            Material mat = TerrainToolMaterialCache.Get("Hidden/TerrainTools/CloneBrush");
            if (mat == null)
                return false;

            BrushTransform xform = TerrainPaintUtility.CalculateBrushTransform(terrain, editContext.uv, editContext.brushSize, ui.brushRotation);
            PaintContext dstCtx = TerrainPaintUtility.BeginPaintHeightmap(terrain, xform.GetBrushXYBounds(), 1);
            PaintContext srcCtx = null;
            RTHandle filterRT = null;
            try
            {
                Texture cloneTex = dstCtx.sourceRenderTexture;
                Vector4 sampleUVScaleOffset = new Vector4(1f, 1f, 0f, 0f);
                if (m_SnapbackLocation.terrain != null && m_SnapbackLocation.terrain.terrainData != null)
                {
                    Terrain srcTerrain = m_SnapbackLocation.terrain;
                    Vector3 rel = m_SnapbackLocation.pos - srcTerrain.transform.position;
                    Vector3 sz = srcTerrain.terrainData.size;
                    Vector2 srcUv = new Vector2(
                        sz.x > 1e-4f ? Mathf.Clamp01(rel.x / sz.x) : 0.5f,
                        sz.z > 1e-4f ? Mathf.Clamp01(rel.z / sz.z) : 0.5f);
                    BrushTransform srcXform = TerrainPaintUtility.CalculateBrushTransform(srcTerrain, srcUv, editContext.brushSize, ui.brushRotation);
                    srcCtx = TerrainPaintUtility.BeginPaintHeightmap(srcTerrain, srcXform.GetBrushXYBounds(), 1);
                    if (srcCtx != null && srcCtx.sourceRenderTexture != null)
                        cloneTex = srcCtx.sourceRenderTexture;
                }

                if (ui.hasEnabledFilters)
                {
                    filterRT = RTUtils.GetTempHandle(dstCtx.sourceRenderTexture.width, dstCtx.sourceRenderTexture.height, 0, FilterUtility.defaultFormat);
                }
                Utility.GenerateAndSetFilterRT(ui, dstCtx.sourceRenderTexture, filterRT != null ? filterRT.RT : null, mat);
                Utility.SetupMaterialForPainting(dstCtx, xform, mat);
                mat.SetTexture("_CloneTex", cloneTex);
                mat.SetVector("_SampleUVScaleOffset", sampleUVScaleOffset);
                mat.SetTexture("_BrushTex", editContext.brushTexture != null ? editContext.brushTexture : Texture2D.whiteTexture);
                mat.SetVector("_BrushParams", new Vector4(editContext.brushStrength, 0f, 0f, 0f));
                Graphics.Blit(dstCtx.sourceRenderTexture, dstCtx.destinationRenderTexture, mat, 1);
                TerrainPaintUtility.EndPaintHeightmap(dstCtx, "Terrain Paint - Sculpt/Clone");
                return true;
            }
            finally
            {
                if (filterRT != null) RTUtils.Release(filterRT);
                if (srcCtx != null) TerrainPaintUtility.ReleaseContextResources(srcCtx);
            }
        }
    }
}
