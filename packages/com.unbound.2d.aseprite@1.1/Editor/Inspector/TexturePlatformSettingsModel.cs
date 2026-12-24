#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor.U2D.Aseprite.Common;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    internal class TexturePlatformSettingsModal : ITexturePlatformSettingsDataProvider
    {
        private readonly AsepriteImporter[] m_Importers;

        public TexturePlatformSettingsModal(AsepriteImporter[] importers)
        {
            m_Importers = importers ?? System.Array.Empty<AsepriteImporter>();
        }

        public bool textureTypeHasMultipleDifferentValues
        {
            get
            {
                if (m_Importers.Length <= 1)
                    return false;
                TextureImporterType first = m_Importers[0].textureType;
                for (int i = 1; i < m_Importers.Length; i++)
                {
                    if (m_Importers[i].textureType != first)
                        return true;
                }
                return false;
            }
        }

        public TextureImporterType textureType =>
            m_Importers.Length > 0 ? m_Importers[0].textureType : TextureImporterType.Sprite;

        public SpriteImportMode spriteImportMode =>
            m_Importers.Length > 0 ? m_Importers[0].spriteImportMode : SpriteImportMode.Multiple;

        public SerializedProperty platformSettingsArray => null;

        public string GetBuildTargetName(SerializedProperty sp) => PlatformSettingsUtilities.DefaultPlatformName;

        public int GetTargetCount() => m_Importers.Length;

        public TextureImporterPlatformSettings GetPlatformTextureSettings(int i, string name)
        {
            if (i < 0 || i >= m_Importers.Length)
                return PlatformSettingsUtilities.CreateDefaultPlatformSettings();

            var list = m_Importers[i].platformSettingsList;
            var found = PlatformSettingsUtilities.FindOrDefault(list, name, fallbackToDefault: true);
            return PlatformSettingsUtilities.ClonePlatformSettings(found);
        }

        public bool ShowPresetSettings() => false;

        public bool DoesSourceTextureHaveAlpha(int v) => true;

        public bool IsSourceTextureHDR(int v) => false;

        public void SetPlatformTextureSettings(int i, TextureImporterPlatformSettings platformSettings)
        {
            if (i < 0 || i >= m_Importers.Length || platformSettings == null)
                return;
            m_Importers[i].SetImporterPlatformSettings(platformSettings);
        }

        public void GetImporterSettings(int i, TextureImporterSettings settings)
        {
            if (i < 0 || i >= m_Importers.Length || settings == null)
                return;
            m_Importers[i].textureImporterSettings.CopyTo(settings);
        }
    }
}
#endif
