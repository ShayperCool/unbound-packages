using UnityEditor.Build.Content;

namespace UnityEditor.Build.Pipeline.Utilities
{
    internal static class GraphicsSettingsApi
    {
        public static BuildUsageTagGlobal GetGlobalUsage()
        {
            return ContentBuildInterface.GetGlobalUsageFromGraphicsSettings();
        }
    }
}
