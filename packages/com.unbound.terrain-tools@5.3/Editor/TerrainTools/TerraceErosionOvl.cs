using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal class TerraceErosionOvl : TerrainToolsPaintTool<TerraceErosionOvl>
    {
        [Serializable]
        internal class TerraceToolSerializedProperties
        {
            public float m_FeatureSize = 10f;
            public float m_BevelAmountInterior = 0.25f;
            public float m_JitterTerraceCount = 0f;
        }

        public override bool HasBrushFilters => true;
        public override string GetName() => "Sculpt/Terrace";
        public override string GetDescription() => "Shapes terrain into stepped terraces.";

        public override void OnEnable() => EnsureCommonUI();
        public override void OnEnterToolMode() => EnsureCommonUI().OnEnterToolMode();
        public override void OnExitToolMode() => EnsureCommonUI().OnExitToolMode();
        public override void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext) => EnsureCommonUI().OnInspectorGUI(terrain, editContext);
        public override void OnSceneGUI(Terrain terrain, IOnSceneGUI editContext) => EnsureCommonUI().OnSceneGUI(terrain, editContext);
        public override void OnRenderBrushPreview(Terrain terrain, IOnSceneGUI editContext) => RenderDefaultPreview(terrain, editContext);

        public override bool OnPaint(Terrain terrain, IOnPaint editContext)
        {
            return PaintHeightWithShader(terrain, editContext, "Hidden/TerrainTools/TerraceErosion", 0, new Vector4(editContext.brushStrength, 10f, 0f, 0f));
        }
    }
}
