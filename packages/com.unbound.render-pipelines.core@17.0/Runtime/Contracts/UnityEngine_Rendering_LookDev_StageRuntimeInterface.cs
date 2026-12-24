// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering.LookDev
{
    public partial class StageRuntimeInterface
    {
        public object SRPData;
        public StageRuntimeInterface(global::System.Func<bool, global::UnityEngine.GameObject> AddGameObject, global::System.Func<global::UnityEngine.Camera> GetCamera, global::System.Func<global::UnityEngine.Light> GetSunLight) {  }
        public global::UnityEngine.Camera camera { get => default; }
        public global::UnityEngine.Light sunLight { get => default; }
        public global::UnityEngine.GameObject AddGameObject(bool persistent = false) { return default; }
    }
}
