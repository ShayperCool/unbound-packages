#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.Build;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite.Common
{
    [Serializable]
    internal class TexturePlatformSettingsHelper
    {
        [SerializeField]
        private List<TexturePlatformSettings> m_PlatformSettings = new List<TexturePlatformSettings>();

        private readonly ITexturePlatformSettingsDataProvider m_DataProvider;

        public static string defaultPlatformName
        {
            get
            {
                string name = TextureImporter.defaultPlatformName;
                return string.IsNullOrEmpty(name) ? "DefaultTexturePlatform" : name;
            }
        }

        public TexturePlatformSettingsHelper(ITexturePlatformSettingsDataProvider dataProvider)
        {
            m_DataProvider = dataProvider;
            m_PlatformSettings = new List<TexturePlatformSettings>();

            if (dataProvider != null)
            {
                var defaultSettings = new TexturePlatformSettings(
                    defaultPlatformName,
                    BuildTarget.NoTarget,
                    dataProvider,
                    null);
                m_PlatformSettings.Add(defaultSettings);

                BuildPlatform[] validPlatforms = BaseTextureImportPlatformSettings.GetBuildPlayerValidPlatforms();
                if (validPlatforms != null)
                {
                    for (int i = 0; i < validPlatforms.Length; i++)
                    {
                        var bp = validPlatforms[i];
                        if (bp == null || string.IsNullOrEmpty(bp.name))
                            continue;
                        m_PlatformSettings.Add(new TexturePlatformSettings(
                            bp.name,
                            bp.defaultTarget,
                            dataProvider,
                            () => m_PlatformSettings.Count > 0 ? m_PlatformSettings[0] : null));
                    }
                }
            }
        }

        public TextureImporterType textureType =>
            m_DataProvider != null ? m_DataProvider.textureType : TextureImporterType.Default;

        public SpriteImportMode spriteImportMode =>
            m_DataProvider != null ? m_DataProvider.spriteImportMode : SpriteImportMode.None;

        public bool textureTypeHasMultipleDifferentValues =>
            m_DataProvider != null && m_DataProvider.textureTypeHasMultipleDifferentValues;

        public static string GetBuildTargetGroupName(BuildTarget target)
        {
            string name = BuildPipeline.GetBuildTargetGroupName(target);
            if (!string.IsNullOrEmpty(name))
                return name;
            BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(target);
            return group != BuildTargetGroup.Unknown ? group.ToString() : "Standalone";
        }

        public bool HasModified()
        {
            if (m_PlatformSettings == null)
                return false;
            for (int i = 0; i < m_PlatformSettings.Count; i++)
            {
                if (m_PlatformSettings[i] != null && m_PlatformSettings[i].model != null && m_PlatformSettings[i].model.HasChanged())
                    return true;
            }
            return false;
        }

        public void Apply()
        {
            if (m_PlatformSettings == null || m_PlatformSettings.Count == 0)
                return;
            var baseList = new List<BaseTextureImportPlatformSettings>(m_PlatformSettings.Count);
            for (int i = 0; i < m_PlatformSettings.Count; i++)
                baseList.Add(m_PlatformSettings[i]);
            BaseTextureImportPlatformSettings.ApplyPlatformSettings(baseList);
        }

        public void ShowPlatformSpecificSettings()
        {
            if (m_PlatformSettings == null || m_PlatformSettings.Count == 0)
                return;
            var baseList = new List<BaseTextureImportPlatformSettings>(m_PlatformSettings.Count);
            for (int i = 0; i < m_PlatformSettings.Count; i++)
                baseList.Add(m_PlatformSettings[i]);
            BaseTextureImportPlatformSettings.ShowPlatformSpecificSettings(baseList);
        }
    }
}
#endif
