// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::System.Serializable]
    internal partial class ProbeVolumeBakingProcessSettings
    {
        internal enum SettingsVersion { Initial = 0, Latest = 1 }
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.ProbeVolumeBakingProcessSettings.SettingsVersion m_Version;
        public global::UnityEngine.Rendering.ProbeDilationSettings dilationSettings;
        public global::UnityEngine.Rendering.VirtualOffsetSettings virtualOffsetSettings;
    }
}
