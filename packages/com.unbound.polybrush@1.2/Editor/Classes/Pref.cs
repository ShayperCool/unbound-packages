// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEditor.SettingsManagement;

namespace UnityEditor.Polybrush
{
    internal class Pref<T> : UserSetting<T>
    {
        internal Pref(string key, T value, SettingsScope scope = SettingsScope.Project)
            : base(PolybrushSettings.instance, key, value, scope)
        {
        }

        internal Pref(Settings settings, string key, T value, SettingsScope scope = SettingsScope.Project)
            : base(settings, key, value, scope)
        {
        }
    }
}
