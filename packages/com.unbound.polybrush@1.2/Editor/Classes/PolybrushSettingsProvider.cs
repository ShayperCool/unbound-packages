// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEditor.SettingsManagement;

namespace UnityEditor.Polybrush
{
    internal static class PolybrushSettingsProvider
    {
        const string k_PreferencesPath = "Preferences/Polybrush";

        [SettingsProvider]
        static SettingsProvider CreateSettingsProvider()
        {
            return new UserSettingsProvider(
                k_PreferencesPath,
                PolybrushSettings.instance,
                new[] { typeof(PolybrushSettingsProvider).Assembly },
                SettingsScope.User);
        }
    }
}
