#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.U2D.Common;
using UnityEngine;

namespace UnityEditor.U2D.PSD
{
    public partial class PSDImporter
    {
        public TextureImporterType textureType
        {
            get => m_TextureImporterSettings.textureType;
            set
            {
                if (value != TextureImporterType.Sprite && value != TextureImporterType.Default)
                    throw new ArgumentException($"Unsupported textureType '{value}'. PSDImporter only supports TextureImporterType.Sprite and TextureImporterType.Default.");
                m_TextureImporterSettings.textureType = value;
                EditorUtility.SetDirty(this);
            }
        }

        public SpriteImportMode spriteImportMode
        {
            get => (SpriteImportMode)m_TextureImporterSettings.spriteMode;
            set
            {
                if (value != SpriteImportMode.Multiple && value != SpriteImportMode.Single)
                    throw new ArgumentException($"Unsupported spriteImportMode '{value}'. PSDImporter only supports SpriteImportMode.Single and SpriteImportMode.Multiple.");
                m_TextureImporterSettings.spriteMode = (int)value;
                EditorUtility.SetDirty(this);
            }
        }

        public SpriteMeshType spriteMeshType
        {
            get => m_TextureImporterSettings.spriteMeshType;
            set
            {
                m_TextureImporterSettings.spriteMeshType = value;
                EditorUtility.SetDirty(this);
            }
        }

        public float spritePixelsPerUnit
        {
            get => m_TextureImporterSettings.spritePixelsPerUnit;
            set
            {
                m_TextureImporterSettings.spritePixelsPerUnit = value;
                EditorUtility.SetDirty(this);
            }
        }

        public bool useMosaicMode
        {
            get => m_MosaicLayers;
            set
            {
                m_MosaicLayers = value;
                EditorUtility.SetDirty(this);
            }
        }

        public bool useCharacterMode
        {
            get => m_CharacterMode;
            set
            {
                m_CharacterMode = value;
                EditorUtility.SetDirty(this);
            }
        }

        public uint mosiacPadding
        {
            get => (uint)Math.Max(0, m_Padding);
            set
            {
                m_Padding = (int)value;
                EditorUtility.SetDirty(this);
            }
        }

        public ushort spriteSizeExpand
        {
            get => m_SpriteSizeExpand;
            set
            {
                m_SpriteSizeExpand = value;
                m_SpriteSizeExpandChanged = true;
                EditorUtility.SetDirty(this);
            }
        }

        public SecondarySpriteTexture[] secondarySpriteTextures
        {
            get => m_SecondarySpriteTextures;
            set
            {
                m_SecondarySpriteTextures = value;
                EditorUtility.SetDirty(this);
            }
        }

        public bool isReadable
        {
            get => m_TextureImporterSettings.readable;
            set
            {
                m_TextureImporterSettings.readable = value;
                EditorUtility.SetDirty(this);
            }
        }

        public int anisoLevel
        {
            get => m_TextureImporterSettings.aniso;
            set
            {
                m_TextureImporterSettings.aniso = value;
                EditorUtility.SetDirty(this);
            }
        }

        public bool borderMipmap
        {
            get => m_TextureImporterSettings.borderMipmap;
            set
            {
                m_TextureImporterSettings.borderMipmap = value;
                EditorUtility.SetDirty(this);
            }
        }

        public bool fadeout
        {
            get => m_TextureImporterSettings.fadeOut;
            set
            {
                m_TextureImporterSettings.fadeOut = value;
                EditorUtility.SetDirty(this);
            }
        }

        public FilterMode filterMode
        {
            get => m_TextureImporterSettings.filterMode;
            set
            {
                m_TextureImporterSettings.filterMode = value;
                EditorUtility.SetDirty(this);
            }
        }

        public float mipMapBias
        {
            get => m_TextureImporterSettings.mipmapBias;
            set
            {
                m_TextureImporterSettings.mipmapBias = value;
                EditorUtility.SetDirty(this);
            }
        }

        public bool mipmapEnabled
        {
            get => m_TextureImporterSettings.mipmapEnabled;
            set
            {
                m_TextureImporterSettings.mipmapEnabled = value;
                EditorUtility.SetDirty(this);
            }
        }

        public int mipmapFadeDistanceStart
        {
            get => m_TextureImporterSettings.mipmapFadeDistanceStart;
            set
            {
                m_TextureImporterSettings.mipmapFadeDistanceStart = value;
                EditorUtility.SetDirty(this);
            }
        }

        public int mipmapFadeDistanceEnd
        {
            get => m_TextureImporterSettings.mipmapFadeDistanceEnd;
            set
            {
                m_TextureImporterSettings.mipmapFadeDistanceEnd = value;
                EditorUtility.SetDirty(this);
            }
        }

        public TextureImporterMipFilter mipmapFilter
        {
            get => m_TextureImporterSettings.mipmapFilter;
            set
            {
                m_TextureImporterSettings.mipmapFilter = value;
                EditorUtility.SetDirty(this);
            }
        }

        public bool mipMapsPreserveCoverage
        {
            get => m_TextureImporterSettings.mipMapsPreserveCoverage;
            set
            {
                m_TextureImporterSettings.mipMapsPreserveCoverage = value;
                EditorUtility.SetDirty(this);
            }
        }

        public bool streamingMipmaps
        {
            get => m_TextureImporterSettings.streamingMipmaps;
            set
            {
                m_TextureImporterSettings.streamingMipmaps = value;
                EditorUtility.SetDirty(this);
            }
        }

        public int streamingMipmapsPriority
        {
            get => m_TextureImporterSettings.streamingMipmapsPriority;
            set
            {
                m_TextureImporterSettings.streamingMipmapsPriority = Mathf.Clamp(value, -128, 127);
                EditorUtility.SetDirty(this);
            }
        }

        public TextureWrapMode wrapMode
        {
            get => m_TextureImporterSettings.wrapMode;
            set
            {
                m_TextureImporterSettings.wrapMode = value;
                EditorUtility.SetDirty(this);
            }
        }

        public TextureWrapMode wrapModeU
        {
            get => m_TextureImporterSettings.wrapModeU;
            set
            {
                m_TextureImporterSettings.wrapModeU = value;
                EditorUtility.SetDirty(this);
            }
        }

        public TextureWrapMode wrapModeV
        {
            get => m_TextureImporterSettings.wrapModeV;
            set
            {
                m_TextureImporterSettings.wrapModeV = value;
                EditorUtility.SetDirty(this);
            }
        }

        public TextureWrapMode wrapModeW
        {
            get => m_TextureImporterSettings.wrapModeW;
            set
            {
                m_TextureImporterSettings.wrapModeW = value;
                EditorUtility.SetDirty(this);
            }
        }

        public TextureImporterPlatformSettings GetImporterPlatformSettings(BuildTarget buildTarget)
        {
            string buildTargetName = TexturePlatformSettingsHelper.GetBuildTargetGroupName(buildTarget);
            return GetPlatformSettingsByName(buildTargetName);
        }

        internal TextureImporterPlatformSettings GetPlatformSettingsByName(string buildTargetName)
        {
            string defaultName = TexturePlatformSettingsHelper.defaultPlatformName;
            TextureImporterPlatformSettings defaultEntry = null;

            if (m_PlatformSettings != null)
            {
                for (int i = 0; i < m_PlatformSettings.Count; i++)
                {
                    var ps = m_PlatformSettings[i];
                    if (ps == null)
                        continue;
                    if (ps.overridden && string.Equals(ps.name, buildTargetName, StringComparison.Ordinal))
                    {
                        var copy = new TextureImporterPlatformSettings();
                        ps.CopyTo(copy);
                        return copy;
                    }
                    if (string.Equals(ps.name, defaultName, StringComparison.Ordinal))
                        defaultEntry = ps;
                }
            }

            if (defaultEntry != null)
            {
                var copy = new TextureImporterPlatformSettings();
                defaultEntry.CopyTo(copy);
                return copy;
            }

            return new TextureImporterPlatformSettings
            {
                name = string.IsNullOrEmpty(buildTargetName) ? defaultName : buildTargetName,
                overridden = false
            };
        }

        public void SetImporterPlatformSettings(TextureImporterPlatformSettings setting)
        {
            if (setting == null)
                return;

            if (m_PlatformSettings == null)
                m_PlatformSettings = new List<TextureImporterPlatformSettings>();

            var copy = new TextureImporterPlatformSettings();
            setting.CopyTo(copy);

            bool replaced = false;
            for (int i = 0; i < m_PlatformSettings.Count; i++)
            {
                if (m_PlatformSettings[i] != null &&
                    string.Equals(m_PlatformSettings[i].name, copy.name, StringComparison.Ordinal))
                {
                    m_PlatformSettings[i] = copy;
                    replaced = true;
                    break;
                }
            }

            if (!replaced)
                m_PlatformSettings.Add(copy);

            m_PlatformSettingsDirtyTick = DateTime.UtcNow.Ticks;
            EditorUtility.SetDirty(this);
        }
    }
}
#endif
