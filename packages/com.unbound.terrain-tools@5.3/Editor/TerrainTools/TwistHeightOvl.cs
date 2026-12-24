using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal class TwistHeightToolOvl : TerrainToolsPaintTool<TwistHeightToolOvl>
    {
        [SerializeField] private float m_TwistAmount = 100f;
        [SerializeField] private bool m_AffectMaterials = true;
        [SerializeField] private bool m_AffectHeight = true;

        public override bool HasBrushFilters => true;
        public override string GetName() => "Transform/Twist";
        public override string GetDescription() => "Twists terrain height features around the brush center.";

        public override void OnEnable() => EnsureCommonUI();
        public override void OnEnterToolMode() => EnsureCommonUI().OnEnterToolMode();
        public override void OnExitToolMode() => EnsureCommonUI().OnExitToolMode();
        public override void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext) => EnsureCommonUI().OnInspectorGUI(terrain, editContext);
        public override void OnSceneGUI(Terrain terrain, IOnSceneGUI editContext) => EnsureCommonUI().OnSceneGUI(terrain, editContext);
        public override void OnRenderBrushPreview(Terrain terrain, IOnSceneGUI editContext) => RenderDefaultPreview(terrain, editContext);

        public override bool OnPaint(Terrain terrain, IOnPaint editContext)
        {
            return PaintHeightWithShader(terrain, editContext, "Hidden/TerrainTools/TwistHeight", 0, new Vector4(editContext.brushStrength * m_TwistAmount * 0.01f, 0f, 0f, 0f));
        }
    }
}
