using UnityEngine;

namespace UnityEditor.TerrainTools
{
    public interface IBrushSmoothController
    {
        bool active { get; }
        int kernelSize { get; set; }
        void OnEnterToolMode();
        void OnExitToolMode();
        void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext);
        bool OnPaint(Terrain terrain, IOnPaint editContext, float brushSize, float brushRotation, float brushStrength, Vector2 uv);
        void OnSceneGUI(Terrain terrain, IOnSceneGUI editContext);
    }
}
