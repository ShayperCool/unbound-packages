using UnityEngine;

namespace UnityEditor.Build.Pipeline.Utilities
{
    internal static class QualitySettingsApi
    {
        public static int GetQualityLevelCount()
        {
            return QualitySettings.names != null ? QualitySettings.names.Length : 0;
        }
    }
}
