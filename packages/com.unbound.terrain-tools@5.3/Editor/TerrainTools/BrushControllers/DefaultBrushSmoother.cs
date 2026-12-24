using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal class DefaultBrushSmoother : IBrushSmoothController
    {
        public bool active { get; private set; }
        public int kernelSize { get; set; } = 3;

        public void OnEnterToolMode() => active = false;
        public void OnExitToolMode() => active = false;
        public void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext) { }
        public bool OnPaint(Terrain terrain, IOnPaint editContext, float brushSize, float brushRotation, float brushStrength, Vector2 uv) => false;
        public void OnSceneGUI(Terrain terrain, IOnSceneGUI editContext) { }
    }
}
