using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal class BridgeToolOvl : TerrainToolsPaintTool<BridgeToolOvl>
    {
        [Serializable]
        internal class BridgeToolSerializedProperties
        {
            public AnimationCurve widthProfile = AnimationCurve.Linear(0f, 1f, 1f, 1f);
            public AnimationCurve heightProfile = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            public AnimationCurve strengthProfile = AnimationCurve.Linear(0f, 1f, 1f, 1f);
            public AnimationCurve jitterProfile = AnimationCurve.Linear(0f, 0f, 1f, 0f);
        }

        public override bool HasBrushFilters => true;
        public override string GetName() => "Sculpt/Bridge";
        public override string GetDescription() => "Connects two terrain points with a sculpted bridge.";

        public override void OnEnable() => EnsureCommonUI();
        public override void OnEnterToolMode() => EnsureCommonUI().OnEnterToolMode();
        public override void OnExitToolMode() => EnsureCommonUI().OnExitToolMode();
        public override void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext) => EnsureCommonUI().OnInspectorGUI(terrain, editContext);
        public override void OnSceneGUI(Terrain terrain, IOnSceneGUI editContext) => EnsureCommonUI().OnSceneGUI(terrain, editContext);
        public override void OnRenderBrushPreview(Terrain terrain, IOnSceneGUI editContext) => RenderDefaultPreview(terrain, editContext);

        public override bool OnPaint(Terrain terrain, IOnPaint editContext)
        {
            return PaintHeightWithShader(terrain, editContext, "Hidden/TerrainTools/SimpleHeightBlend", 0, new Vector4(editContext.brushStrength, 0f, 0f, 0f));
        }
    }
}
