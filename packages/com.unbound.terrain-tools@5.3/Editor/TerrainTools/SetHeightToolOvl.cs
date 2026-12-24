using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal class SetHeightToolOvl : TerrainToolsPaintTool<SetHeightToolOvl>
    {
        public enum HeightSpace { World = 0, Local = 1 }
        [SerializeField] private float m_TargetHeight = 0f;
        [SerializeField] private HeightSpace m_HeightSpace = HeightSpace.World;

        public override bool HasBrushFilters => true;
        public override string GetName() => "Set Height";
        public override string GetDescription() => "Sets terrain height toward a target elevation.";

        public override void OnEnable() => EnsureCommonUI();
        public override void OnEnterToolMode() => EnsureCommonUI().OnEnterToolMode();
        public override void OnExitToolMode() => EnsureCommonUI().OnExitToolMode();
        public override void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext) => EnsureCommonUI().OnInspectorGUI(terrain, editContext);
        public override void OnSceneGUI(Terrain terrain, IOnSceneGUI editContext) => EnsureCommonUI().OnSceneGUI(terrain, editContext);
        public override void OnRenderBrushPreview(Terrain terrain, IOnSceneGUI editContext) => RenderDefaultPreview(terrain, editContext);

        public override bool OnPaint(Terrain terrain, IOnPaint editContext)
        {
            return PaintHeightWithShader(terrain, editContext, "Hidden/TerrainTools/SetExactHeight", 0, new Vector4(editContext.brushStrength, m_TargetHeight / Mathf.Max(terrain.terrainData.size.y * 2f, 1e-4f), 0f, 0f));
        }
    }
}
