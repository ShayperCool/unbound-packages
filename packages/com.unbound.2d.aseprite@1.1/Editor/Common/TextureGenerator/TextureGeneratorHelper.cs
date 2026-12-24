#if UNITY_EDITOR
using System;
using Unity.Collections;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite.Common
{
    internal interface ITextureSettings
    {
        void FillTextureGenerationSettings(ref TextureGenerationSettings settings);
    }

    [Serializable]
    internal class TextureSettings : ITextureSettings
    {
        [SerializeField] private bool m_ColorTexture = true;
        [SerializeField] private bool m_Readable = false;
        [SerializeField] private TextureImporterNPOTScale m_NPOTScale = TextureImporterNPOTScale.ToNearest;
        [SerializeField] private FilterMode m_FilterMode = FilterMode.Point;
        [SerializeField] private int m_Aniso = 1;
        [SerializeField] private bool m_EnablePostProcessor = false;

        private string m_AssetPath = string.Empty;
        private bool m_ContainsAlpha = true;
        private bool m_Hdr = false;
        private SecondarySpriteTexture[] m_SecondaryTextures;
        private TextureImporterSwizzle m_SwizzleR = TextureImporterSwizzle.R;
        private TextureImporterSwizzle m_SwizzleG = TextureImporterSwizzle.G;
        private TextureImporterSwizzle m_SwizzleB = TextureImporterSwizzle.B;
        private TextureImporterSwizzle m_SwizzleA = TextureImporterSwizzle.A;

        public string assetPath { get => m_AssetPath; set => m_AssetPath = value; }
        public bool enablePostProcessor { get => m_EnablePostProcessor; set => m_EnablePostProcessor = value; }
        public bool colorTexture { get => m_ColorTexture; set => m_ColorTexture = value; }
        public bool readable { get => m_Readable; set => m_Readable = value; }
        public TextureImporterNPOTScale npotScale { get => m_NPOTScale; set => m_NPOTScale = value; }
        public FilterMode filterMode { get => m_FilterMode; set => m_FilterMode = value; }
        public int aniso { get => m_Aniso; set => m_Aniso = value; }
        public bool containsAlpha { get => m_ContainsAlpha; set => m_ContainsAlpha = value; }
        public bool hdr { get => m_Hdr; set => m_Hdr = value; }
        public SecondarySpriteTexture[] secondaryTextures { get => m_SecondaryTextures; set => m_SecondaryTextures = value; }
        public TextureImporterSwizzle swizzleR { get => m_SwizzleR; set => m_SwizzleR = value; }
        public TextureImporterSwizzle swizzleG { get => m_SwizzleG; set => m_SwizzleG = value; }
        public TextureImporterSwizzle swizzleB { get => m_SwizzleB; set => m_SwizzleB = value; }
        public TextureImporterSwizzle swizzleA { get => m_SwizzleA; set => m_SwizzleA = value; }

        void ITextureSettings.FillTextureGenerationSettings(ref TextureGenerationSettings settings)
        {
            settings.assetPath = m_AssetPath;
            settings.enablePostProcessor = m_EnablePostProcessor;
            settings.secondarySpriteTextures = m_SecondaryTextures;

            if (settings.sourceTextureInformation != null)
            {
                settings.sourceTextureInformation.containsAlpha = m_ContainsAlpha;
                settings.sourceTextureInformation.hdr = m_Hdr;
            }

            var tis = settings.textureImporterSettings;
            if (tis != null)
            {
                tis.sRGBTexture = m_ColorTexture;
                tis.readable = m_Readable;
                tis.npotScale = m_NPOTScale;
                tis.filterMode = m_FilterMode;
                tis.aniso = m_Aniso;
                tis.swizzleR = m_SwizzleR;
                tis.swizzleG = m_SwizzleG;
                tis.swizzleB = m_SwizzleB;
                tis.swizzleA = m_SwizzleA;
            }
        }
    }

    [Serializable]
    internal class TextureSpriteSettings : ITextureSettings
    {
        [SerializeField] private string m_PackingTag = string.Empty;
        [SerializeField] private float m_PixelsPerUnit = 100f;
        [SerializeField] private SpriteMeshType m_MeshType = SpriteMeshType.Tight;
        [SerializeField] private uint m_ExtrudeEdges = 1u;

        private bool m_QualifyForPacking;
        private SpriteImportData[] m_SpriteSheetData;
        private SpriteImportMode m_SpriteMode = SpriteImportMode.Multiple;
        private bool m_GenerateFallbackPhysicsShape;

        public string packingTag { get => m_PackingTag; set => m_PackingTag = value; }
        public float pixelsPerUnit { get => m_PixelsPerUnit; set => m_PixelsPerUnit = value; }
        public SpriteMeshType meshType { get => m_MeshType; set => m_MeshType = value; }
        public uint extrudeEdges { get => m_ExtrudeEdges; set => m_ExtrudeEdges = value; }
        public bool qualifyForPacking { get => m_QualifyForPacking; set => m_QualifyForPacking = value; }
        public SpriteImportData[] spriteSheetData { get => m_SpriteSheetData; set => m_SpriteSheetData = value; }
        public SpriteImportMode spriteMode { get => m_SpriteMode; set => m_SpriteMode = value; }
        public bool generateFallbackPhysicsShape { get => m_GenerateFallbackPhysicsShape; set => m_GenerateFallbackPhysicsShape = value; }

        void ITextureSettings.FillTextureGenerationSettings(ref TextureGenerationSettings settings)
        {
            settings.spritePackingTag = m_PackingTag;
            settings.qualifyForSpritePacking = m_QualifyForPacking;
            settings.spriteImportData = m_SpriteSheetData;

            var tis = settings.textureImporterSettings;
            if (tis != null)
            {
                tis.spritePixelsPerUnit = m_PixelsPerUnit;
                tis.spriteMeshType = m_MeshType;
                tis.spriteExtrude = m_ExtrudeEdges;
                tis.spriteMode = (int)m_SpriteMode;
                tis.spriteGenerateFallbackPhysicsShape = m_GenerateFallbackPhysicsShape;
            }
        }
    }

    [Serializable]
    internal class TextureWrapSettings : ITextureSettings
    {
        [SerializeField] private TextureWrapMode m_WrapMode = TextureWrapMode.Clamp;
        [SerializeField] private TextureWrapMode m_WrapModeU = TextureWrapMode.Clamp;
        [SerializeField] private TextureWrapMode m_WrapModeV = TextureWrapMode.Clamp;
        [SerializeField] private TextureWrapMode m_WrapModeW = TextureWrapMode.Clamp;

        public TextureWrapMode wrapMode { get => m_WrapMode; set => m_WrapMode = value; }
        public TextureWrapMode wrapModeU { get => m_WrapModeU; set => m_WrapModeU = value; }
        public TextureWrapMode wrapModeV { get => m_WrapModeV; set => m_WrapModeV = value; }
        public TextureWrapMode wrapModeW { get => m_WrapModeW; set => m_WrapModeW = value; }

        void ITextureSettings.FillTextureGenerationSettings(ref TextureGenerationSettings settings)
        {
            var tis = settings.textureImporterSettings;
            if (tis != null)
            {
                tis.wrapMode = m_WrapMode;
                tis.wrapModeU = m_WrapModeU;
                tis.wrapModeV = m_WrapModeV;
                tis.wrapModeW = m_WrapModeW;
            }
        }
    }

    [Serializable]
    internal class TextureAlphaSettings : ITextureSettings
    {
        [SerializeField] private float m_AlphaTolerance = 0.5f;
        [SerializeField] private TextureImporterAlphaSource m_AlphaSource = TextureImporterAlphaSource.FromInput;

        private bool m_AlphaIsTransparency = true;

        public float alphaTolerance { get => m_AlphaTolerance; set => m_AlphaTolerance = value; }
        public TextureImporterAlphaSource alphaSource { get => m_AlphaSource; set => m_AlphaSource = value; }
        public bool alphaIsTransparency { get => m_AlphaIsTransparency; set => m_AlphaIsTransparency = value; }

        void ITextureSettings.FillTextureGenerationSettings(ref TextureGenerationSettings settings)
        {
            var tis = settings.textureImporterSettings;
            if (tis != null)
            {
                tis.alphaTestReferenceValue = m_AlphaTolerance;
                tis.alphaSource = m_AlphaSource;
                tis.alphaIsTransparency = m_AlphaIsTransparency;
            }
        }
    }

    [Serializable]
    internal class TextureMipmapSettings : ITextureSettings
    {
        [SerializeField] private TextureImporterMipFilter m_Filter = TextureImporterMipFilter.BoxFilter;
        [SerializeField] private float m_Bias = 0f;
        [SerializeField] private bool m_BorderMipmap = false;
        [SerializeField] private bool m_Fadeout = false;
        [SerializeField] private bool m_PreserveCoverage = false;
        [SerializeField] private int m_FadeDistanceStart = 1;
        [SerializeField] private int m_FadeDistanceEnd = 3;
        [SerializeField] private bool m_StreamingMipmaps = false;
        [SerializeField] private int m_StreamingMipmapsPriority = 0;

        private bool m_Enabled = false;

        public bool enabled { get => m_Enabled; set => m_Enabled = value; }
        public TextureImporterMipFilter filter { get => m_Filter; set => m_Filter = value; }
        public float bias { get => m_Bias; set => m_Bias = value; }
        public bool borderMipmap { get => m_BorderMipmap; set => m_BorderMipmap = value; }
        public bool fadeout { get => m_Fadeout; set => m_Fadeout = value; }
        public bool preserveCoverage { get => m_PreserveCoverage; set => m_PreserveCoverage = value; }
        public int fadeDistanceStart { get => m_FadeDistanceStart; set => m_FadeDistanceStart = value; }
        public int fadeDistanceEnd { get => m_FadeDistanceEnd; set => m_FadeDistanceEnd = value; }
        public bool streamingMipmaps { get => m_StreamingMipmaps; set => m_StreamingMipmaps = value; }
        public int streamingMipmapsPriority { get => m_StreamingMipmapsPriority; set => m_StreamingMipmapsPriority = value; }

        void ITextureSettings.FillTextureGenerationSettings(ref TextureGenerationSettings settings)
        {
            var tis = settings.textureImporterSettings;
            if (tis != null)
            {
                tis.mipmapEnabled = m_Enabled;
                tis.mipmapFilter = m_Filter;
                tis.mipmapBias = m_Bias;
                tis.borderMipmap = m_BorderMipmap;
                tis.fadeOut = m_Fadeout;
                tis.mipMapsPreserveCoverage = m_PreserveCoverage;
                tis.mipmapFadeDistanceStart = m_FadeDistanceStart;
                tis.mipmapFadeDistanceEnd = m_FadeDistanceEnd;
                tis.streamingMipmaps = m_StreamingMipmaps;
                tis.streamingMipmapsPriority = m_StreamingMipmapsPriority;
            }
        }
    }

    [Serializable]
    internal class TextureNormalSettings : ITextureSettings
    {
        [SerializeField] private TextureImporterNormalFilter m_Filter = TextureImporterNormalFilter.Standard;
        [SerializeField] private bool m_GenerateFromGrayScale = false;
        [SerializeField] private float m_Bumpiness = 0.25f;

        public TextureImporterNormalFilter filter { get => m_Filter; set => m_Filter = value; }
        public bool generateFromGrayScale { get => m_GenerateFromGrayScale; set => m_GenerateFromGrayScale = value; }
        public float bumpiness { get => m_Bumpiness; set => m_Bumpiness = value; }

        void ITextureSettings.FillTextureGenerationSettings(ref TextureGenerationSettings settings)
        {
            var tis = settings.textureImporterSettings;
            if (tis != null)
            {
                tis.normalMapFilter = m_Filter;
                tis.convertToNormalMap = m_GenerateFromGrayScale;
                tis.heightmapScale = m_Bumpiness;
            }
        }
    }

    [Serializable]
    internal class TextureCubemapSettings : ITextureSettings
    {
        [SerializeField] private TextureImporterCubemapConvolution m_Convolution = TextureImporterCubemapConvolution.None;
        [SerializeField] private TextureImporterGenerateCubemap m_Mode = TextureImporterGenerateCubemap.AutoCubemap;
        [SerializeField] private bool m_Seamless = false;

        public TextureImporterCubemapConvolution convolution { get => m_Convolution; set => m_Convolution = value; }
        public TextureImporterGenerateCubemap mode { get => m_Mode; set => m_Mode = value; }
        public bool seamless { get => m_Seamless; set => m_Seamless = value; }

        void ITextureSettings.FillTextureGenerationSettings(ref TextureGenerationSettings settings)
        {
            var tis = settings.textureImporterSettings;
            if (tis != null)
            {
                tis.cubemapConvolution = m_Convolution;
                tis.generateCubemap = m_Mode;
                tis.seamlessCubemap = m_Seamless;
            }
        }
    }

    internal static class TextureGeneratorHelper
    {
        public static TextureGenerationOutput GenerateTextureSprite(
            NativeArray<Color32> buffer,
            int bufferWidth,
            int bufferHeight,
            TextureImporterSettings importerSettings,
            TextureImporterPlatformSettings platformSettings,
            SpriteImportData[] sprites,
            string assetPath,
            string spritePackingTag,
            SecondarySpriteTexture[] secondaryTextures,
            bool enablePostProcessor = false)
        {
            var genSettings = new TextureGenerationSettings(importerSettings.textureType);
            importerSettings.CopyTo(genSettings.textureImporterSettings);

            genSettings.assetPath = assetPath ?? string.Empty;
            genSettings.enablePostProcessor = enablePostProcessor;
            genSettings.spritePackingTag = spritePackingTag ?? string.Empty;
            genSettings.qualifyForSpritePacking = !string.IsNullOrEmpty(spritePackingTag);
            genSettings.spriteImportData = sprites;
            genSettings.secondarySpriteTextures = secondaryTextures;
            genSettings.platformSettings = platformSettings ?? new TextureImporterPlatformSettings
            {
                name = "DefaultTexturePlatform",
                maxTextureSize = 2048,
                textureCompression = TextureImporterCompression.Uncompressed,
                compressionQuality = 50
            };
            genSettings.sourceTextureInformation = new SourceTextureInformation
            {
                width = bufferWidth,
                height = bufferHeight,
                containsAlpha = true,
                hdr = false
            };

            return TextureGenerator.GenerateTexture(genSettings, buffer);
        }
    }
}
#endif
