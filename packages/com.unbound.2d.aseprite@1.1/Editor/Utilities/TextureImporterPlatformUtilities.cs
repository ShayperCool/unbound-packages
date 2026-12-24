#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.U2D.Aseprite.Common;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    internal static class TextureImporterPlatformUtilities
    {
        public static TextureImporterPlatformSettings GetActivePlatformSettings(
            List<TextureImporterPlatformSettings> platformSettings,
            BuildTarget buildTarget)
        {
            string targetName = PlatformSettingsUtilities.GetPlatformName(buildTarget);
            var targetSettings = PlatformSettingsUtilities.FindOrDefault(platformSettings, targetName, fallbackToDefault: false);
            if (targetSettings != null && targetSettings.overridden)
                return PlatformSettingsUtilities.ClonePlatformSettings(targetSettings);

            var def = PlatformSettingsUtilities.FindOrDefault(platformSettings, PlatformSettingsUtilities.DefaultPlatformName, fallbackToDefault: true);
            return PlatformSettingsUtilities.ClonePlatformSettings(def);
        }

        public static TextureImporterPlatformSettings GetPlatformSettingsForTarget(
            List<TextureImporterPlatformSettings> platformSettings,
            BuildTarget buildTarget)
        {
            string targetName = PlatformSettingsUtilities.GetPlatformName(buildTarget);
            var existing = PlatformSettingsUtilities.FindOrDefault(platformSettings, targetName, fallbackToDefault: false);
            if (existing != null)
                return PlatformSettingsUtilities.ClonePlatformSettings(existing);

            var def = PlatformSettingsUtilities.FindOrDefault(platformSettings, PlatformSettingsUtilities.DefaultPlatformName, fallbackToDefault: true);
            var clone = PlatformSettingsUtilities.ClonePlatformSettings(def);
            clone.name = targetName;
            clone.overridden = false;
            return clone;
        }

        public static void SetPlatformSettings(
            List<TextureImporterPlatformSettings> platformSettings,
            TextureImporterPlatformSettings setting)
        {
            if (platformSettings == null || setting == null)
                return;

            string name = string.IsNullOrEmpty(setting.name) ? PlatformSettingsUtilities.DefaultPlatformName : setting.name;
            var clone = PlatformSettingsUtilities.ClonePlatformSettings(setting);
            clone.name = name;

            for (int i = 0; i < platformSettings.Count; i++)
            {
                var item = platformSettings[i];
                if (item == null) continue;
                if (string.Equals(item.name, name, StringComparison.OrdinalIgnoreCase) ||
                    (PlatformSettingsUtilities.IsDefaultPlatformName(name) && PlatformSettingsUtilities.IsDefaultPlatformName(item.name)))
                {
                    platformSettings[i] = clone;
                    return;
                }
            }

            platformSettings.Add(clone);
        }

        public static bool RequiresSquareTexture(TextureImporterPlatformSettings platformSettings)
        {
            if (platformSettings == null)
                return false;
            return InternalEditorBridge.IsImporterFormatSquareOnly(platformSettings.format);
        }
    }
}
#endif
