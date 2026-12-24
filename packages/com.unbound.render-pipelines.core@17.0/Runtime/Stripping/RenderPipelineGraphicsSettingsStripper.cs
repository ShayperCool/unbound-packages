// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    internal partial class RenderPipelineGraphicsSettingsStripper
    {
        internal partial class Report
        {
            [global::System.Serializable]
            internal partial class Export
            {
                public uint totalSettings;
                public uint totalSettingsOnPlayer;
                public global::System.Collections.Generic.List<global::UnityEngine.Rendering.RenderPipelineGraphicsSettingsStripper.Report.SettingsStrippingInfo> settings;
            }
            [global::System.Serializable]
            internal partial class SettingsStrippingInfo
            {
                public string type;
                public bool isAvailableInPlayerBuild;
                public bool strippersDefined;
            }
        }
    }
}
