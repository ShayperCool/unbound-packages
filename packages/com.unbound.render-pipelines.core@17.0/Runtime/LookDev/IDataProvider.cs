// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering.LookDev
{
    public partial interface IDataProvider
    {
        global::System.Collections.Generic.IEnumerable<string> supportedDebugModes { get; }
        void Cleanup(global::UnityEngine.Rendering.LookDev.StageRuntimeInterface SRI);
        void FirstInitScene(global::UnityEngine.Rendering.LookDev.StageRuntimeInterface stage);
        void GetShadowMask(ref global::UnityEngine.RenderTexture output, global::UnityEngine.Rendering.LookDev.StageRuntimeInterface stage);
        void OnBeginRendering(global::UnityEngine.Rendering.LookDev.StageRuntimeInterface stage);
        void OnEndRendering(global::UnityEngine.Rendering.LookDev.StageRuntimeInterface stage);
        void UpdateDebugMode(int debugIndex);
        void UpdateSky(global::UnityEngine.Camera camera, global::UnityEngine.Rendering.LookDev.Sky sky, global::UnityEngine.Rendering.LookDev.StageRuntimeInterface stage);
    }
}
