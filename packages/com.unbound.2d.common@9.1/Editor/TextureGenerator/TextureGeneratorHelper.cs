using System;
using Unity.Collections;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace UnityEditor.U2D.Common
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
        [SerializeField] private TextureImporterNPOTScale m_NPOTScale = TextureImporterNPOTScale.None;
        [SerializeField] private FilterMode m_FilterMode = FilterMode.Bilinear;
        [SerializeField] private int m_Aniso = 1;
        [SerializeField] private bool m_EnablePostProcessor = false;
        [SerializeField] private TextureImporterSwizzle m_SwizzleR = TextureImporterSwizzle.R;
        [SerializeField] private TextureImporterSwizzle m_SwizzleG = TextureImporterSwizzle.G;
        [SerializeField] private TextureImporterSwizzle m_SwizzleB = TextureImporterSwizzle.B;
        [SerializeField] private TextureImporterSwizzle m_SwizzleA = TextureImporterSwizzle.A;

        private string m_AssetPath = string.Empty;
        private bool m_ContainsAlpha;
        private bool m_Hdr;
        private SecondarySpriteTexture[] m_SecondaryTextures;

        public TextureSettings()
        {
        }

        public TextureSettings(
            string assetPath,
            bool enablePostProcessor,
            bool colorTexture,
            bool readable,
            TextureImporterNPOTScale npotScale,
            FilterMode filterMode,
            int aniso,
            bool sourceContainsAlpha,
            bool sourceWasHDR)
        {
            m_AssetPath = assetPath;
            m_EnablePostProcessor = enablePostProcessor;
            m_ColorTexture = colorTexture;
            m_Readable = readable;
            m_NPOTScale = npotScale;
            m_FilterMode = filterMode;
            m_Aniso = aniso;
            m_ContainsAlpha = sourceContainsAlpha;
            m_Hdr = sourceWasHDR;
        }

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

        public TextureSpriteSettings()
        {
        }

        public TextureSpriteSettings(
            string packingTag,
            int pixelsPerUnit,
            SpriteMeshType meshType,
            uint extrudeEdges,
            bool qualifyForPacking,
            SpriteImportData[] spriteSheetData = null)
        {
            m_PackingTag = packingTag ?? string.Empty;
            m_PixelsPerUnit = pixelsPerUnit;
            m_MeshType = meshType;
            m_ExtrudeEdges = extrudeEdges;
            m_QualifyForPacking = qualifyForPacking;
            m_SpriteSheetData = spriteSheetData;
        }

        public string packingTag { get => m_PackingTag; set => m_PackingTag = value; }
        public float pixelsPerUnit { get => m_PixelsPerUnit; set => m_PixelsPerUnit = value; }
        public SpriteMeshType meshType { get => m_MeshType; set => m_MeshType = value; }
        public uint extrudeEdges { get => m_ExtrudeEdges; set => m_ExtrudeEdges = value; }
        public bool qualifyForPacking { get => m_QualifyForPacking; set => m_QualifyForPacking = value; }
        public SpriteImportData[] spriteSheetData { get => m_SpriteSheetData; set => m_SpriteSheetData = value; }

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
                tis.spriteMode = (m_SpriteSheetData != null && m_SpriteSheetData.Length > 1)
                    ? (int)SpriteImportMode.Multiple
                    : (int)SpriteImportMode.Single;
            }
        }
    }

    [Serializable]
    internal class TextureWrapSettings : ITextureSettings
    {
        [SerializeField] private TextureWrapMode m_WrapMode = TextureWrapMode.Repeat;
        [SerializeField] private TextureWrapMode m_WrapModeU = TextureWrapMode.Repeat;
        [SerializeField] private TextureWrapMode m_WrapModeV = TextureWrapMode.Repeat;
        [SerializeField] private TextureWrapMode m_WrapModeW = TextureWrapMode.Repeat;

        public TextureWrapSettings()
        {
        }

        public TextureWrapSettings(
            TextureWrapMode wrapMpde,
            TextureWrapMode wrapModeU,
            TextureWrapMode wrapModeV,
            TextureWrapMode wrapModeW)
        {
            m_WrapMode = wrapMpde;
            m_WrapModeU = wrapModeU;
            m_WrapModeV = wrapModeV;
            m_WrapModeW = wrapModeW;
        }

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

        public TextureAlphaSettings()
        {
        }

        public TextureAlphaSettings(TextureImporterAlphaSource alphaSource, float alphaTolerance)
        {
            m_AlphaSource = alphaSource;
            m_AlphaTolerance = alphaTolerance;
        }

        public TextureImporterAlphaSource alphaSource { get => m_AlphaSource; set => m_AlphaSource = value; }
        public float alphaTolerance { get => m_AlphaTolerance; set => m_AlphaTolerance = value; }

        void ITextureSettings.FillTextureGenerationSettings(ref TextureGenerationSettings settings)
        {
            var tis = settings.textureImporterSettings;
            if (tis != null)
            {
                tis.alphaIsTransparency = true;
                tis.alphaSource = m_AlphaSource;
                tis.alphaTestReferenceValue = m_AlphaTolerance;
            }
        }
    }

    [Serializable]
    internal class TextureMipmapSettings : ITextureSettings
    {
        [SerializeField] private TextureImporterMipFilter m_Filter = TextureImporterMipFilter.BoxFilter;
        [SerializeField] private bool m_BorderMipmap = false;
        [SerializeField] private bool m_Fadeout = false;
        [SerializeField] private bool m_PreserveCoverage = false;
        [SerializeField] private int m_FadeDistanceStart = 1;
        [SerializeField] private int m_FadeDistanceEnd = 3;
        [SerializeField] private bool m_StreamingMipmaps = false;
        [SerializeField] private int m_StreamingMipmapsPriority = 0;

        public TextureMipmapSettings()
        {
        }

        public TextureMipmapSettings(
            TextureImporterMipFilter filter,
            bool borderMipmap,
            bool fadeout,
            bool preserveCoverage,
            int fadeDistanceStart,
            int fadeDistanceEnd,
            bool streamingMipmaps,
            int streamingMipmapsPriority)
        {
            m_Filter = filter;
            m_BorderMipmap = borderMipmap;
            m_Fadeout = fadeout;
            m_PreserveCoverage = preserveCoverage;
            m_FadeDistanceStart = fadeDistanceStart;
            m_FadeDistanceEnd = fadeDistanceEnd;
            m_StreamingMipmaps = streamingMipmaps;
            m_StreamingMipmapsPriority = streamingMipmapsPriority;
        }

        public TextureImporterMipFilter filter { get => m_Filter; set => m_Filter = value; }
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
                tis.mipmapEnabled = true;
                tis.mipmapFilter = m_Filter;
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

        public TextureNormalSettings()
        {
        }

        public TextureNormalSettings(TextureImporterNormalFilter filter, bool generateFromGrayScale, float bumpiness)
        {
            m_Filter = filter;
            m_GenerateFromGrayScale = generateFromGrayScale;
            m_Bumpiness = bumpiness;
        }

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

        public TextureCubemapSettings()
        {
        }

        public TextureCubemapSettings(
            TextureImporterCubemapConvolution convolution,
            TextureImporterGenerateCubemap mode,
            bool seamless)
        {
            m_Convolution = convolution;
            m_Mode = mode;
            m_Seamless = seamless;
        }

        public TextureImporterCubemapConvolution convolution { get => m_Convolution; set => m_Convolution = value; }
        public TextureImporterGenerateCubemap mode { get => m_Mode; set => m_Mode = value; }
        public bool seamless { get => m_Seamless; set => m_Seamless = value; }

        void ITextureSettings.FillTextureGenerationSettings(ref TextureGenerationSettings settings)
        {
            var tis = settings.textureImporterSettings;
            if (tis != null)
            {
                tis.textureShape = TextureImporterShape.TextureCube;
                tis.cubemapConvolution = m_Convolution;
                tis.generateCubemap = m_Mode;
                tis.seamlessCubemap = m_Seamless;
            }
        }
    }

    internal static class TextureGeneratorHelper
    {
        public static TextureSettings ExtractTextureSettings(this TextureImporterSettings tis)
        {
            if (tis == null) return new TextureSettings();
            var s = new TextureSettings
            {
                colorTexture = tis.sRGBTexture,
                readable = tis.readable,
                npotScale = tis.npotScale,
                filterMode = tis.filterMode,
                aniso = tis.aniso,
                swizzleR = tis.swizzleR,
                swizzleG = tis.swizzleG,
                swizzleB = tis.swizzleB,
                swizzleA = tis.swizzleA,
            };
            return s;
        }

        public static TextureSpriteSettings ExtractTextureSpriteSettings(this TextureImporterSettings tis)
        {
            if (tis == null) return new TextureSpriteSettings();
            return new TextureSpriteSettings
            {
                pixelsPerUnit = tis.spritePixelsPerUnit,
                meshType = tis.spriteMeshType,
                extrudeEdges = tis.spriteExtrude,
            };
        }

        public static TextureWrapSettings ExtractTextureWrapSettings(this TextureImporterSettings tis)
        {
            if (tis == null) return new TextureWrapSettings();
            return new TextureWrapSettings(tis.wrapMode, tis.wrapModeU, tis.wrapModeV, tis.wrapModeW);
        }

        public static TextureAlphaSettings ExtractTextureAlphaSettings(this TextureImporterSettings settings)
        {
            if (settings == null || !settings.alphaIsTransparency)
                return null;
            return new TextureAlphaSettings(settings.alphaSource, settings.alphaTestReferenceValue);
        }

        public static TextureMipmapSettings ExtractTextureMipmapSettings(this TextureImporterSettings settings)
        {
            if (settings == null || !settings.mipmapEnabled)
                return null;
            return new TextureMipmapSettings(
                settings.mipmapFilter,
                settings.borderMipmap,
                settings.fadeOut,
                settings.mipMapsPreserveCoverage,
                settings.mipmapFadeDistanceStart,
                settings.mipmapFadeDistanceEnd,
                settings.streamingMipmaps,
                settings.streamingMipmapsPriority);
        }

        public static TextureNormalSettings ExtractTextureNormalSettings(this TextureImporterSettings settings)
        {
            if (settings == null) return new TextureNormalSettings();
            return new TextureNormalSettings(settings.normalMapFilter, settings.convertToNormalMap, settings.heightmapScale);
        }

        public static TextureCubemapSettings ExtractTextureCubemapSettings(this TextureImporterSettings settings)
        {
            if (settings == null || settings.textureShape != TextureImporterShape.TextureCube)
                return null;
            return new TextureCubemapSettings(settings.cubemapConvolution, settings.generateCubemap, settings.seamlessCubemap);
        }

        private static TextureGenerationOutput GenerateInternal(
            TextureImporterType type,
            NativeArray<Color32> buffer,
            int bufferWidth,
            int bufferHeight,
            TextureSettings settings,
            TextureImporterPlatformSettings platformSettings,
            bool disableAlphaWhenNull,
            TextureAlphaSettings alphaSettings,
            TextureMipmapSettings mipmapSettings,
            ITextureSettings extra1 = null,
            ITextureSettings extra2 = null,
            ITextureSettings extra3 = null)
        {
            var gen = new TextureGenerationSettings(type);
            gen.sourceTextureInformation.width = bufferWidth;
            gen.sourceTextureInformation.height = bufferHeight;
            if (platformSettings != null)
                gen.platformSettings = platformSettings;

            if (gen.textureImporterSettings != null)
            {
                if (mipmapSettings == null)
                    gen.textureImporterSettings.mipmapEnabled = false;
                if (disableAlphaWhenNull && alphaSettings == null)
                    gen.textureImporterSettings.alphaIsTransparency = false;
            }

            if (settings != null)
                ((ITextureSettings)settings).FillTextureGenerationSettings(ref gen);

            if (alphaSettings != null) ((ITextureSettings)alphaSettings).FillTextureGenerationSettings(ref gen);
            if (mipmapSettings != null) ((ITextureSettings)mipmapSettings).FillTextureGenerationSettings(ref gen);
            if (extra1 != null) extra1.FillTextureGenerationSettings(ref gen);
            if (extra2 != null) extra2.FillTextureGenerationSettings(ref gen);
            if (extra3 != null) extra3.FillTextureGenerationSettings(ref gen);

            return TextureGenerator.GenerateTexture(gen, buffer);
        }

        public static TextureGenerationOutput GenerateTextureDefault(
            NativeArray<Color32> buffer,
            int bufferWidth,
            int bufferHeight,
            TextureSettings settings,
            TextureImporterPlatformSettings platformSettings,
            TextureAlphaSettings alphaSettings = null,
            TextureMipmapSettings mipmapSettings = null,
            TextureCubemapSettings cubemapSettings = null,
            TextureWrapSettings wrapSettings = null)
        {
            return GenerateInternal(TextureImporterType.Default, buffer, bufferWidth, bufferHeight, settings, platformSettings, true, alphaSettings, mipmapSettings, cubemapSettings, wrapSettings);
        }

        public static TextureGenerationOutput GenerateTextureSprite(
            NativeArray<Color32> buffer,
            int bufferWidth,
            int bufferHeight,
            TextureSettings settings,
            TextureImporterPlatformSettings platformSettings,
            TextureSpriteSettings spriteSettings,
            TextureAlphaSettings alphaSettings = null,
            TextureMipmapSettings mipmapSettings = null,
            TextureWrapSettings wrapSettings = null)
        {
            return GenerateInternal(TextureImporterType.Sprite, buffer, bufferWidth, bufferHeight, settings, platformSettings, true, alphaSettings, mipmapSettings, spriteSettings, wrapSettings);
        }

        public static TextureGenerationOutput GenerateLightmap(
            NativeArray<Color32> buffer,
            int bufferWidth,
            int bufferHeight,
            TextureSettings settings,
            TextureImporterPlatformSettings platformSettings,
            TextureMipmapSettings mipmapSettings = null,
            TextureWrapSettings wrapSettings = null)
        {
            return GenerateInternal(TextureImporterType.Lightmap, buffer, bufferWidth, bufferHeight, settings, platformSettings, false, null, mipmapSettings, wrapSettings);
        }

        public static TextureGenerationOutput GenerateCookie(
            NativeArray<Color32> buffer,
            int bufferWidth,
            int bufferHeight,
            TextureSettings settings,
            TextureImporterPlatformSettings platformSettings,
            TextureAlphaSettings alphaSettings = null,
            TextureMipmapSettings mipmapSettings = null,
            TextureCubemapSettings cubemapSettings = null,
            TextureWrapSettings wrapSettings = null)
        {
            return GenerateInternal(TextureImporterType.Cookie, buffer, bufferWidth, bufferHeight, settings, platformSettings, true, alphaSettings, mipmapSettings, cubemapSettings, wrapSettings);
        }

        public static TextureGenerationOutput GenerateNormalMap(
            NativeArray<Color32> buffer,
            int bufferWidth,
            int bufferHeight,
            TextureSettings settings,
            TextureImporterPlatformSettings platformSettings,
            TextureNormalSettings normalSettings,
            TextureMipmapSettings mipmapSettings = null,
            TextureCubemapSettings cubemapSettings = null,
            TextureWrapSettings wrapSettings = null)
        {
            return GenerateInternal(TextureImporterType.NormalMap, buffer, bufferWidth, bufferHeight, settings, platformSettings, false, null, mipmapSettings, normalSettings, cubemapSettings, wrapSettings);
        }

        public static TextureGenerationOutput GenerateTextureGUI(
            NativeArray<Color32> buffer,
            int bufferWidth,
            int bufferHeight,
            TextureSettings settings,
            TextureImporterPlatformSettings platformSettings,
            TextureAlphaSettings alphaSettings = null,
            TextureMipmapSettings mipmapSettings = null,
            TextureWrapSettings wrapSettings = null)
        {
            return GenerateInternal(TextureImporterType.GUI, buffer, bufferWidth, bufferHeight, settings, platformSettings, true, alphaSettings, mipmapSettings, wrapSettings);
        }

        public static TextureGenerationOutput GenerateTextureSingleChannel(
            NativeArray<Color32> buffer,
            int bufferWidth,
            int bufferHeight,
            TextureSettings settings,
            TextureImporterPlatformSettings platformSettings,
            TextureAlphaSettings alphaSettings = null,
            TextureMipmapSettings mipmapSettings = null,
            TextureCubemapSettings cubemapSettings = null,
            TextureWrapSettings wrapSettings = null)
        {
            return GenerateInternal(TextureImporterType.SingleChannel, buffer, bufferWidth, bufferHeight, settings, platformSettings, true, alphaSettings, mipmapSettings, cubemapSettings, wrapSettings);
        }

        public static TextureGenerationOutput GenerateTextureCursor(
            NativeArray<Color32> buffer,
            int bufferWidth,
            int bufferHeight,
            TextureSettings settings,
            TextureImporterPlatformSettings platformSettings,
            TextureAlphaSettings alphaSettings = null,
            TextureMipmapSettings mipmapSettings = null,
            TextureWrapSettings wrapSettings = null)
        {
            return GenerateInternal(TextureImporterType.Cursor, buffer, bufferWidth, bufferHeight, settings, platformSettings, true, alphaSettings, mipmapSettings, wrapSettings);
        }
    }
}
