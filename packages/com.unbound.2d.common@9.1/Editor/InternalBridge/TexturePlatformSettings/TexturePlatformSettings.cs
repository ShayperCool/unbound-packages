using System;
using System.Collections.Generic;
using UnityEditor.Build;
using UnityEngine;

namespace UnityEditor.U2D.Common
{
    internal interface ITexturePlatformSettingsDataProvider
    {
        bool textureTypeHasMultipleDifferentValues { get; }
        TextureImporterType textureType { get; }
        SpriteImportMode spriteImportMode { get; }
        SerializedProperty platformSettingsArray { get; }
        string GetBuildTargetName(SerializedProperty sp);
        int GetTargetCount();
        TextureImporterPlatformSettings GetPlatformTextureSettings(int i, string name);
        bool ShowPresetSettings();
        bool DoesSourceTextureHaveAlpha(int v);
        bool IsSourceTextureHDR(int v);
        void SetPlatformTextureSettings(int i, TextureImporterPlatformSettings platformSettings);
        void GetImporterSettings(int i, TextureImporterSettings settings);
    }

    [Serializable]
    internal class TexturePlatformSettings : BaseTextureImportPlatformSettings
    {
        private readonly ITexturePlatformSettingsDataProvider m_DataProvider;
        private readonly Func<BaseTextureImportPlatformSettings> m_DefaultSettingsGetter;
        private readonly TextureImportPlatformSettingsData m_Model = new TextureImportPlatformSettingsData();

        public TexturePlatformSettings(
            string name,
            BuildTarget target,
            ITexturePlatformSettingsDataProvider dataProvider,
            Func<BaseTextureImportPlatformSettings> defaultSettingsGetter)
            : base(name, target)
        {
            m_DataProvider = dataProvider;
            m_DefaultSettingsGetter = defaultSettingsGetter;
            m_Model.buildTarget = target;
            Init();
        }

        public override bool textureTypeHasMultipleDifferentValues =>
            m_DataProvider != null && m_DataProvider.textureTypeHasMultipleDifferentValues;

        public override TextureImporterType textureType =>
            m_DataProvider != null ? m_DataProvider.textureType : TextureImporterType.Default;

        public override SpriteImportMode spriteImportMode =>
            m_DataProvider != null ? m_DataProvider.spriteImportMode : SpriteImportMode.None;

        public override TextureImportPlatformSettingsData model => m_Model;

        public override int GetTargetCount() =>
            m_DataProvider != null ? m_DataProvider.GetTargetCount() : 0;

        public override bool ShowPresetSettings() =>
            m_DataProvider != null && m_DataProvider.ShowPresetSettings();

        public override TextureImporterSettings GetImporterSettings(int i)
        {
            var settings = new TextureImporterSettings();
            m_DataProvider?.GetImporterSettings(i, settings);
            return settings;
        }

        public override bool IsSourceTextureHDR(int i) =>
            m_DataProvider != null && m_DataProvider.IsSourceTextureHDR(i);

        public override bool DoesSourceTextureHaveAlpha(int i) =>
            m_DataProvider != null && m_DataProvider.DoesSourceTextureHaveAlpha(i);

        public override TextureImporterPlatformSettings GetPlatformTextureSettings(int i, string name) =>
            m_DataProvider != null ? m_DataProvider.GetPlatformTextureSettings(i, name) : new TextureImporterPlatformSettings { name = name };

        public override BaseTextureImportPlatformSettings GetDefaultImportSettings() =>
            m_DefaultSettingsGetter != null ? m_DefaultSettingsGetter() : this;

        public override void SetPlatformTextureSettings(int i, TextureImporterPlatformSettings platformSettings)
        {
            m_DataProvider?.SetPlatformTextureSettings(i, platformSettings);
        }
    }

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

        internal static List<TextureImporterPlatformSettings> PlatformSettingsNeeded(ITexturePlatformSettingsDataProvider dataProvider)
        {
            var result = new List<TextureImporterPlatformSettings>();
            if (dataProvider == null || dataProvider.GetTargetCount() <= 0)
                return result;

            string defName = defaultPlatformName;
            var defSettings = dataProvider.GetPlatformTextureSettings(0, defName)
                              ?? new TextureImporterPlatformSettings { name = defName };
            if (string.IsNullOrEmpty(defSettings.name))
                defSettings.name = defName;
            result.Add(defSettings);

            BuildPlatform[] validPlatforms = BaseTextureImportPlatformSettings.GetBuildPlayerValidPlatforms();
            if (validPlatforms != null)
            {
                var seen = new HashSet<string>(StringComparer.Ordinal) { defName };
                for (int i = 0; i < validPlatforms.Length; i++)
                {
                    var bp = validPlatforms[i];
                    if (bp == null || string.IsNullOrEmpty(bp.name) || !seen.Add(bp.name))
                        continue;
                    var ps = dataProvider.GetPlatformTextureSettings(0, bp.name);
                    if (ps != null)
                        result.Add(ps);
                }
            }

            return result;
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
