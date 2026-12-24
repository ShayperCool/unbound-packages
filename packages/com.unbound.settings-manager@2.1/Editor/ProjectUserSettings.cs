// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;

namespace UnityEditor.SettingsManagement
{
    /// <summary>
    /// Per-user project-local settings repository stored under <c>UserSettings/Packages/&lt;package&gt;/&lt;name&gt;.json</c>.
    /// </summary>
    [Serializable]
    public class ProjectUserSettings : FileSettingsRepository
    {
        public static string GetUserSettingsPath(string package, string name)
        {
            return k_UserProjectSettingsDirectory + "/" + package + "/" + name + ".json";
        }

        public ProjectUserSettings(string package, string name = "Settings")
            : base(GetUserSettingsPath(package, name))
        {
        }
    }
}
