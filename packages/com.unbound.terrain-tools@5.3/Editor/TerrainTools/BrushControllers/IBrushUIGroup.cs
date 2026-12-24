using System;
using System.Text;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Flags]
    public enum BrushOverlaysGUIFlags
    {
        None = 0,
        Filter = 1,
        Strength = 2,
        Size = 4,
        Rotation = 8,
        Spacing = 16,
        Scatter = 32,
        All = 63,
    }

    public interface IBrushUIGroup
    {
        bool InvertStrength { get; }
        bool allowPaint { get; }
        FilterStack brushMaskFilterStack { get; }
        FilterStackView brushMaskFilterStackView { get; }
        float brushRotation { get; set; }
        float brushRotationJitter { get; set; }
        float brushRotationVal { get; }
        float brushScatter { get; set; }
        float brushSize { get; set; }
        float brushSizeJitter { get; set; }
        float brushSizeMax { get; set; }
        float brushSizeMin { get; set; }
        float brushSizeVal { get; }
        float brushSpacing { get; set; }
        float brushStrength { get; set; }
        float brushStrengthJitter { get; set; }
        float brushStrengthMax { get; set; }
        float brushStrengthMin { get; set; }
        float brushStrengthVal { get; }
        bool hasBrushRotation { get; }
        bool hasBrushScatter { get; }
        bool hasBrushSize { get; }
        bool hasBrushSpacing { get; }
        bool hasBrushStrength { get; }
        bool hasEnabledFilters { get; }
        bool isInUse { get; }
        bool isRaycastHitUnderCursorValid { get; }
        bool isSmoothing { get; }
        RaycastHit raycastHitUnderCursor { get; }
        Terrain terrainUnderCursor { get; }
        string validationMessage { get; set; }

        void AppendBrushInfo(Terrain terrain, IOnSceneGUI editContext, StringBuilder builder);
        void GenerateBrushMask(IBrushRenderUnderCursor brushRender, RenderTexture destinationRenderTexture);
        void GenerateBrushMask(RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture);
        void GenerateBrushMask(Terrain terrain, RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture);
        void GenerateBrushMask(Terrain terrain, RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture, Vector3 position, float scale, float rotation);
        bool ModifierActive(BrushModifierKey k);
        void OnEnterToolMode();
        void OnExitToolMode();
        void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext, bool overlays, BrushGUIEditFlags brushFlags = BrushGUIEditFlags.SelectAndInspect, BrushOverlaysGUIFlags brushOverlaysFlags = BrushOverlaysGUIFlags.All);
        void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext, BrushGUIEditFlags brushFlags = BrushGUIEditFlags.SelectAndInspect);
        void OnPaint(Terrain terrain, IOnPaint editContext);
        void OnSceneGUI2D(Terrain terrain, IOnSceneGUI editContext);
        void OnSceneGUI(Terrain terrain, IOnSceneGUI editContext);
        bool ScatterBrushStamp(ref Terrain terrain, ref Vector2 uv);
    }
}
