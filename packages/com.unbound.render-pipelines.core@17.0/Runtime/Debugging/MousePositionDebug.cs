// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public partial class MousePositionDebug
    {
        public MousePositionDebug() {  }
        private static readonly MousePositionDebug s_Instance = new MousePositionDebug();
        public static global::UnityEngine.Rendering.MousePositionDebug instance => s_Instance;
        public void Build() {  }
        public void Cleanup() {  }
        public global::UnityEngine.Vector2 GetMouseClickPosition(float ScreenHeight) { return default; }
        public global::UnityEngine.Vector2 GetMousePosition(float ScreenHeight, bool sceneView) { return default; }
        internal partial class GameViewEventCatcher : global::UnityEngine.MonoBehaviour
        {
        }
    }
}
