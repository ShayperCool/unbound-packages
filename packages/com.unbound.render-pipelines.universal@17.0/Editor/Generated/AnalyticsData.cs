// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEditor.Rendering.Universal.PostProcessDataAnalytics.Analytic
{
    [global::System.Serializable]
    internal partial class AnalyticsData
    {
        public string property;
        public string usage;
    }

}

namespace UnityEditor.Rendering.Universal.UniversalAnalytics.Analytic
{
    [global::System.Serializable]
    internal partial class AnalyticsData
    {
        public string[] renderer_data;
        public int renderer_data_amount;
        public string[] renderer_features;
        public int renderer_features_amount;
        public string main_light_rendering_mode;
        public string additional_light_rendering_mode;
    }

}
