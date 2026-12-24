#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.U2D.Aseprite.Common;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    internal static class PlatformSettingsUtilities
    {
        public const string DefaultPlatformName = "Default";

        public static TextureImporterPlatformSettings CreateDefaultPlatformSettings()
        {
            return new TextureImporterPlatformSettings
            {
                name = DefaultPlatformName,
                overridden = false,
                ignorePlatformSupport = false,
                maxTextureSize = 2048,
                resizeAlgorithm = TextureResizeAlgorithm.Mitchell,
                format = TextureImporterFormat.Automatic,
                textureCompression = TextureImporterCompression.Uncompressed,
                compressionQuality = 50,
                crunchedCompression = false,
                allowsAlphaSplitting = false,
                androidETC2FallbackOverride = AndroidETC2FallbackOverride.UseBuildSettings
            };
        }

        public static TextureImporterPlatformSettings ClonePlatformSettings(TextureImporterPlatformSettings source)
        {
            if (source == null)
                return CreateDefaultPlatformSettings();

            var copy = new TextureImporterPlatformSettings();
            source.CopyTo(copy);
            return copy;
        }

        public static bool IsDefaultPlatformName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return true;
            return string.Equals(name, DefaultPlatformName, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(name, "DefaultTexturePlatform", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(name, TexturePlatformSettingsHelper.defaultPlatformName, StringComparison.OrdinalIgnoreCase);
        }

        public static string GetPlatformName(BuildTarget buildTarget)
        {
            if (buildTarget == BuildTarget.NoTarget)
                return DefaultPlatformName;
            return TexturePlatformSettingsHelper.GetBuildTargetGroupName(buildTarget);
        }

        public static TextureImporterPlatformSettings FindOrDefault(
            List<TextureImporterPlatformSettings> list,
            string platformName,
            bool fallbackToDefault)
        {
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    var item = list[i];
                    if (item == null) continue;
                    if (string.Equals(item.name, platformName, StringComparison.OrdinalIgnoreCase))
                        return item;
                    if (IsDefaultPlatformName(platformName) && IsDefaultPlatformName(item.name))
                        return item;
                }

                if (fallbackToDefault)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        var item = list[i];
                        if (item != null && IsDefaultPlatformName(item.name))
                            return item;
                    }
                }
            }

            return fallbackToDefault ? CreateDefaultPlatformSettings() : null;
        }
    }
}
#endif
