using System;
using UnityEngine;
using UnityEngine.TerrainTools;

namespace UnityEditor.TerrainTools
{
    internal class NoiseHeightToolOvl : TerrainToolsPaintTool<NoiseHeightToolOvl>
    {
        public enum CoordinateSpace { World = 0, Brush = 1 }

        [Serializable]
        internal class NoiseToolSettings
        {
            public Vector2 worldHeightRemap = new Vector2(0f, 1f);
            public CoordinateSpace coordSpace = CoordinateSpace.World;
            public string noiseAssetGUID = string.Empty;
        }

        private NoiseSettings m_DefaultNoiseSettings;

        public override bool HasBrushFilters => true;
        public override string GetName() => "Sculpt/Noise";
        public override string GetDescription() => "Applies procedural noise to terrain height.";

        public override void OnEnable() => EnsureCommonUI();
        public override void OnDisable()
        {
            if (m_DefaultNoiseSettings != null)
            {
                UnityEngine.Object.DestroyImmediate(m_DefaultNoiseSettings);
                m_DefaultNoiseSettings = null;
            }
        }
        public override void OnEnterToolMode() => EnsureCommonUI().OnEnterToolMode();
        public override void OnExitToolMode() => EnsureCommonUI().OnExitToolMode();
        public override void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext) => EnsureCommonUI().OnInspectorGUI(terrain, editContext);
        public override void OnSceneGUI(Terrain terrain, IOnSceneGUI editContext) => EnsureCommonUI().OnSceneGUI(terrain, editContext);
        public override void OnRenderBrushPreview(Terrain terrain, IOnSceneGUI editContext) => RenderDefaultPreview(terrain, editContext);

        private NoiseSettings GetOrCreateNoiseSettings()
        {
            if (m_DefaultNoiseSettings == null)
            {
                m_DefaultNoiseSettings = ScriptableObject.CreateInstance<NoiseSettings>();
                m_DefaultNoiseSettings.hideFlags = HideFlags.HideAndDontSave;
            }
            return m_DefaultNoiseSettings;
        }

        public override bool OnPaint(Terrain terrain, IOnPaint editContext)
        {
            if (terrain == null || terrain.terrainData == null || editContext == null)
                return false;

            IBrushUIGroup ui = EnsureCommonUI();
            ui.OnPaint(terrain, editContext);
            if (!ui.allowPaint)
                return false;

            Material mat = TerrainToolMaterialCache.Get("Hidden/TerrainTools/NoiseHeightTool");
            if (mat == null)
                return false;

            BrushTransform xform = TerrainPaintUtility.CalculateBrushTransform(terrain, editContext.uv, editContext.brushSize, ui.brushRotation);
            PaintContext ctx = TerrainPaintUtility.BeginPaintHeightmap(terrain, xform.GetBrushXYBounds(), 1);
            RTHandle noiseRT = null;
            RTHandle filterRT = null;
            try
            {
                noiseRT = RTUtils.GetTempHandle(ctx.sourceRenderTexture.width, ctx.sourceRenderTexture.height, 0, NoiseUtils.singleChannelFormat);
                NoiseUtils.Blit2D(GetOrCreateNoiseSettings(), noiseRT.RT);
                if (ui.hasEnabledFilters)
                {
                    filterRT = RTUtils.GetTempHandle(ctx.sourceRenderTexture.width, ctx.sourceRenderTexture.height, 0, FilterUtility.defaultFormat);
                }
                Utility.GenerateAndSetFilterRT(ui, ctx.sourceRenderTexture, filterRT != null ? filterRT.RT : null, mat);
                Utility.SetupMaterialForPainting(ctx, xform, mat);
                mat.SetTexture("_NoiseTex", noiseRT.RT);
                mat.SetTexture("_BrushTex", editContext.brushTexture != null ? editContext.brushTexture : Texture2D.whiteTexture);
                mat.SetVector("_BrushParams", new Vector4(editContext.brushStrength * 0.01f, 0f, 0f, 0f));
                Graphics.Blit(ctx.sourceRenderTexture, ctx.destinationRenderTexture, mat, 0);
                TerrainPaintUtility.EndPaintHeightmap(ctx, "Terrain Paint - Sculpt/Noise");
                return true;
            }
            finally
            {
                if (filterRT != null) RTUtils.Release(filterRT);
                if (noiseRT != null) RTUtils.Release(noiseRT);
            }
        }
    }
}
