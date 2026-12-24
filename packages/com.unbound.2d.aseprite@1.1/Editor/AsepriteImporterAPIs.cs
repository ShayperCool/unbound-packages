#if UNITY_EDITOR
using System;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    public partial class AsepriteImporter
    {
        public AsepriteImportEventHandler OnPostAsepriteImport { get; set; }

        public AsepriteFile asepriteFile => m_AsepriteFile;

        public Vector2 canvasSize => new Vector2(m_CanvasSize.x, m_CanvasSize.y);

        public FileImportModes importMode
        {
            get => m_AsepriteImporterSettings.fileImportMode;
            set
            {
                m_AsepriteImporterSettings.fileImportMode = value;
                EditorUtility.SetDirty(this);
            }
        }

        public bool includeHiddenLayers
        {
            get => m_AsepriteImporterSettings.importHiddenLayers;
            set
            {
                m_AsepriteImporterSettings.importHiddenLayers = value;
                EditorUtility.SetDirty(this);
            }
        }

        public LayerImportModes layerImportMode
        {
            get => m_AsepriteImporterSettings.layerImportMode;
            set
            {
                m_AsepriteImporterSettings.layerImportMode = value;
                EditorUtility.SetDirty(this);
            }
        }

        public PivotSpaces pivotSpace
        {
            get => m_AsepriteImporterSettings.defaultPivotSpace;
            set
            {
                m_AsepriteImporterSettings.defaultPivotSpace = value;
                EditorUtility.SetDirty(this);
            }
        }

        public SpriteAlignment pivotAlignment
        {
            get => m_AsepriteImporterSettings.defaultPivotAlignment;
            set
            {
                m_AsepriteImporterSettings.defaultPivotAlignment = value;
                EditorUtility.SetDirty(this);
            }
        }

        public Vector2 customPivotPosition
        {
            get => m_AsepriteImporterSettings.customPivotPosition;
            set
            {
                m_AsepriteImporterSettings.customPivotPosition = value;
                EditorUtility.SetDirty(this);
            }
        }

        public uint mosaicPadding
        {
            get => m_AsepriteImporterSettings.mosaicPadding;
            set
            {
                m_AsepriteImporterSettings.mosaicPadding = value;
                EditorUtility.SetDirty(this);
            }
        }

        public uint spritePadding
        {
            get => m_AsepriteImporterSettings.spritePadding;
            set
            {
                m_AsepriteImporterSettings.spritePadding = value;
                EditorUtility.SetDirty(this);
            }
        }

        public bool generateModelPrefab
        {
            get => m_AsepriteImporterSettings.generateModelPrefab;
            set
            {
                m_AsepriteImporterSettings.generateModelPrefab = value;
                EditorUtility.SetDirty(this);
            }
        }

        public bool generateAnimationClips
        {
            get => m_AsepriteImporterSettings.generateAnimationClips;
            set
            {
                m_AsepriteImporterSettings.generateAnimationClips = value;
                EditorUtility.SetDirty(this);
            }
        }

        public bool addSortingGroup
        {
            get => m_AsepriteImporterSettings.addSortingGroup;
            set
            {
                m_AsepriteImporterSettings.addSortingGroup = value;
                EditorUtility.SetDirty(this);
            }
        }

#if UNITY_2023_1_OR_NEWER
        public bool addShadowCasters
        {
            get => m_AsepriteImporterSettings.addShadowCasters;
            set
            {
                m_AsepriteImporterSettings.addShadowCasters = value;
                EditorUtility.SetDirty(this);
            }
        }
#endif

        public bool generatePhysicsShape
        {
            get => m_GeneratePhysicsShape;
            set
            {
                m_GeneratePhysicsShape = value;
                EditorUtility.SetDirty(this);
            }
        }

        public TextureImporterType textureType
        {
            get => m_TextureImporterSettings.textureType;
            set
            {
                if (value != TextureImporterType.Sprite && value != TextureImporterType.Default)
                    throw new ArgumentException($"Unsupported textureType '{value}'. Only TextureImporterType.Sprite and TextureImporterType.Default are supported.", nameof(value));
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
                    throw new ArgumentException($"Unsupported spriteImportMode '{value}'. Only SpriteImportMode.Multiple and SpriteImportMode.Single are supported.", nameof(value));
                m_TextureImporterSettings.spriteMode = (int)value;
                EditorUtility.SetDirty(this);
            }
        }

        public float spritePixelsPerUnit
        {
            get => m_TextureImporterSettings.spritePixelsPerUnit;
            set
            {
                m_TextureImporterSettings.spritePixelsPerUnit = Mathf.Max(1f, value);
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

        public uint spriteExtrude
        {
            get => m_TextureImporterSettings.spriteExtrude;
            set
            {
                m_TextureImporterSettings.spriteExtrude = value;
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

        public int aniso
        {
            get => m_TextureImporterSettings.aniso;
            set
            {
                m_TextureImporterSettings.aniso = value;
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

#if UNITY_2022_2_OR_NEWER
        public bool sRGBTexture
        {
            get => m_TextureImporterSettings.sRGBTexture;
            set
            {
                m_TextureImporterSettings.sRGBTexture = value;
                EditorUtility.SetDirty(this);
            }
        }
#endif

        public bool mipmapEnabled
        {
            get => m_TextureImporterSettings.mipmapEnabled;
            set
            {
                m_TextureImporterSettings.mipmapEnabled = value;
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

        public float mipMapBias
        {
            get => m_TextureImporterSettings.mipmapBias;
            set
            {
                m_TextureImporterSettings.mipmapBias = value;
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

        public TextureImporterPlatformSettings GetImporterPlatformSettings(BuildTarget buildTarget)
        {
            EnsureDefaultsInitialized();
            return TextureImporterPlatformUtilities.GetPlatformSettingsForTarget(m_PlatformSettings, buildTarget);
        }

        public void SetImporterPlatformSettings(TextureImporterPlatformSettings setting)
        {
            if (setting == null)
                throw new ArgumentNullException(nameof(setting));
            EnsureDefaultsInitialized();
            TextureImporterPlatformUtilities.SetPlatformSettings(m_PlatformSettings, setting);
            m_PlatformSettingsDirtyTick++;
            EditorUtility.SetDirty(this);
        }
    }
}
#endif
