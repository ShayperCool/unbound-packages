#if UNITY_EDITOR
using System;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite.Common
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
            m_DataProvider != null
                ? m_DataProvider.GetPlatformTextureSettings(i, name)
                : new TextureImporterPlatformSettings { name = name };

        public override BaseTextureImportPlatformSettings GetDefaultImportSettings() =>
            m_DefaultSettingsGetter != null ? m_DefaultSettingsGetter() : this;

        public override void SetPlatformTextureSettings(int i, TextureImporterPlatformSettings platformSettings)
        {
            m_DataProvider?.SetPlatformTextureSettings(i, platformSettings);
        }
    }
}
#endif
