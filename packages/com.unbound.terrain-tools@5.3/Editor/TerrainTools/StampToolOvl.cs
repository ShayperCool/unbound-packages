using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal class StampToolOvl : TerrainToolsPaintTool<StampToolOvl>
    {
        public enum StampToolBehavior { Brush = 0, Mesh = 1 }
        public enum StampToolMode { Add = 0, Max = 1, Min = 2, Subtract = 3 }

        [Serializable]
        internal class StampToolSerializedProperties
        {
            public StampToolBehavior behavior = StampToolBehavior.Brush;
            public StampToolMode mode = StampToolMode.Max;
            public float stampHeight = 10f;
            public float blendAmount = 0f;
            public Quaternion rotation = Quaternion.identity;
            public Vector3 scale = Vector3.one;
            public string meshAssetGUID = string.Empty;
            public bool showToolSettings = true;
        }

        public override bool HasBrushFilters => true;
        public override string GetName() => "Stamp Terrain";
        public override string GetDescription() => "Stamps height patterns or top-down meshes onto terrain.";

        public override void OnEnable() => EnsureCommonUI();
        public override void OnEnterToolMode() => EnsureCommonUI().OnEnterToolMode();
        public override void OnExitToolMode() => EnsureCommonUI().OnExitToolMode();
        public override void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext) => EnsureCommonUI().OnInspectorGUI(terrain, editContext);
        public override void OnSceneGUI(Terrain terrain, IOnSceneGUI editContext) => EnsureCommonUI().OnSceneGUI(terrain, editContext);
        public override void OnRenderBrushPreview(Terrain terrain, IOnSceneGUI editContext) => RenderDefaultPreview(terrain, editContext);

        public override bool OnPaint(Terrain terrain, IOnPaint editContext)
        {
            return PaintHeightWithShader(terrain, editContext, "Hidden/TerrainEngine/PaintHeightTool", 1, new Vector4(editContext.brushStrength, 0.25f, 0f, 0f));
        }
    }
}
