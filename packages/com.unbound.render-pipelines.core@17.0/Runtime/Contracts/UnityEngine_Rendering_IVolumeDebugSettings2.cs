// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::System.Obsolete("This variant is obsolete and kept only for not breaking user code. Use IVolumeDebugSettings instead. #from(23.2) (UnityUpgradable) -> IVolumeDebugSettings", false)]
    public partial interface IVolumeDebugSettings2 : global::UnityEngine.Rendering.IVolumeDebugSettings
    {
        global::System.Type targetRenderPipeline { get; }
        global::System.Collections.Generic.List<global::System.ValueTuple<string, global::System.Type>> volumeComponentsPathAndType { get; }
    }
}
