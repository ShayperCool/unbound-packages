// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    internal partial class Analytics
    {
        internal partial class BuildTargetAnalytic
        {
            [global::System.Serializable]
            internal partial class BuildTargetAnalyticData
            {
                public string build_target;
                public string render_pipeline_asset_type;
                public int quality_levels;
                public int total_quality_levels_on_project;
            }
        }
        internal partial class VolumePriorityUsageAnalytic
        {
            internal partial class Analytic
            {
                [global::System.Serializable]
                internal partial class Data
                {
                    public string volume_name;
                    public string scene_name;
                    public float priority;
                }
            }
        }
        internal partial class VolumeProfileOverridesAnalytic
        {
            internal partial class Analytic
            {
                [global::System.Serializable]
                internal partial class Data
                {
                    public string volume_profile_asset_guid;
                    public string component_type;
                    public string[] overrided_parameters;
                }
            }
        }
        internal partial class VolumeProfileUsageAnalytic
        {
            internal partial class Analytic
            {
                [global::System.Serializable]
                internal partial class Data
                {
                    public string volume_name;
                    public string scene_name;
                    public string volume_profile_asset_guid;
                }
            }
        }
    }
}
