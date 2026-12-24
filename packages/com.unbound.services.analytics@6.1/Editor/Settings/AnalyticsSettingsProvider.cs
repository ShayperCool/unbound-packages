// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEditor;

namespace Unity.Services.Analytics.Editor.Settings
{
    internal sealed class AnalyticsSettingsProvider : SettingsProvider
    {
        private const string SettingsPath = "Project/Services/Analytics";

        internal AnalyticsSettingsProvider()
            : base(SettingsPath, SettingsScope.Project)
        {
        }

        [SettingsProvider]
        internal static SettingsProvider CreateProvider()
        {
            return new AnalyticsSettingsProvider();
        }
    }
}
