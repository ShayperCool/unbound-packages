// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;

namespace UnityEditor.SettingsManagement
{
    /// <summary>
    /// Project-scoped settings repository stored under <c>ProjectSettings/Packages/&lt;package&gt;/&lt;name&gt;.json</c>.
    /// </summary>
    [Serializable]
    public sealed class PackageSettingsRepository : FileSettingsRepository
    {
        public static string GetSettingsPath(string packageName, string name = "Settings")
        {
            return k_PackageSettingsDirectory + "/" + packageName + "/" + name + ".json";
        }

        public PackageSettingsRepository(string package, string name)
            : base(GetSettingsPath(package, name))
        {
        }
    }
}
