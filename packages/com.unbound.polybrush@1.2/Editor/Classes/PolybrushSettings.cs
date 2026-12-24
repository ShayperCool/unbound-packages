// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEditor.SettingsManagement;

namespace UnityEditor.Polybrush
{
    internal static class PolybrushSettings
    {
        internal const string k_PackageName = "com.unity.polybrush";

        private static Settings s_Instance;

        internal static Settings instance
        {
            get
            {
                if (s_Instance == null)
                    s_Instance = new Settings(k_PackageName);
                return s_Instance;
            }
        }

        internal static void Save()
        {
            instance.Save();
        }

        internal static T Get<T>(string key, SettingsScope scope = SettingsScope.Project, T fallback = default)
        {
            return instance.Get(key, scope, fallback);
        }

        internal static void Set<T>(string key, T value, SettingsScope scope = SettingsScope.Project)
        {
            instance.Set(key, value, scope);
        }

        internal static bool ContainsKey<T>(string key, SettingsScope scope = SettingsScope.Project)
        {
            return instance.ContainsKey<T>(key, scope);
        }

        internal static void DeleteKey<T>(string key, SettingsScope scope = SettingsScope.Project)
        {
            instance.DeleteKey<T>(key, scope);
        }
    }
}
