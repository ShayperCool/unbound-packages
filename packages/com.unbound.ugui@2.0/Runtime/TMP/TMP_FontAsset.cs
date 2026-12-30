// Clean-room Unbound TMP_FontAsset (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

namespace TMPro
{
    [Serializable]
    public partial class TMP_FontAsset : TMP_Asset
    {
        [SerializeField] internal string m_SourceFontFileGUID;
        [SerializeField] internal FontAssetCreationSettings m_CreationSettings;
        [SerializeField] private Font m_SourceFontFile;
        [SerializeField] private string m_SourceFontFilePath;
        [SerializeField] private AtlasPopulationMode m_AtlasPopulationMode = AtlasPopulationMode.Dynamic;
        [SerializeField] internal bool InternalDynamicOS;

        [SerializeField] internal List<Glyph> m_GlyphTable = new List<Glyph>();
        [SerializeField] internal List<TMP_Character> m_CharacterTable = new List<TMP_Character>();
        [SerializeField] internal Texture2D[] m_AtlasTextures;
        [SerializeField] internal int m_AtlasTextureIndex;
        [SerializeField] private bool m_IsMultiAtlasTexturesEnabled;
        [SerializeField] private bool m_GetFontFeatures = true;
        [SerializeField] private bool m_ClearDynamicDataOnBuild = true;
        [SerializeField] internal int m_AtlasWidth;
        [SerializeField] internal int m_AtlasHeight;
        [SerializeField] internal int m_AtlasPadding;
        [SerializeField] internal GlyphRenderMode m_AtlasRenderMode;
        [SerializeField] internal List<GlyphRect> m_UsedGlyphRects = new List<GlyphRect>();
        [SerializeField] internal List<GlyphRect> m_FreeGlyphRects = new List<GlyphRect>();
        [SerializeField] internal TMP_FontFeatureTable m_FontFeatureTable = new TMP_FontFeatureTable();
        [SerializeField] internal bool m_ShouldReimportFontFeatures;
        [SerializeField] internal List<TMP_FontAsset> m_FallbackFontAssetTable = new List<TMP_FontAsset>();
        [SerializeField] private TMP_FontWeightPair[] m_FontWeightTable = new TMP_FontWeightPair[10];
        [SerializeField] private TMP_FontWeightPair[] fontWeights = new TMP_FontWeightPair[10];

        public float normalStyle = 0f;
        public float normalSpacingOffset = 0f;
        public float boldStyle = 0.75f;
        public float boldSpacing = 7f;
        public byte italicStyle = 35;
        public byte tabSize = 10;

        [SerializeField] private FaceInfo_Legacy m_fontInfo;
        [SerializeField] internal List<TMP_Glyph> m_glyphInfoList;
        [FormerlySerializedAs("m_kerningInfo")]
        [SerializeField] internal KerningTable m_KerningTable = new KerningTable();
        [SerializeField] private List<TMP_FontAsset> fallbackFontAssets;
        public Texture2D atlas;

        private Dictionary<uint, Glyph> m_GlyphLookupDictionary;
        private Dictionary<uint, TMP_Character> m_CharacterLookupDictionary;
        private readonly TMP_Character[] m_AsciiLookup = new TMP_Character[128];
        private bool m_LookupInitialized;
        private bool m_FaceLoaded;
        private HashSet<uint> m_MissingUnicodes;
        private readonly List<uint> m_ScratchNewGlyphIndices = new List<uint>();

        private static readonly List<Texture2D> s_PendingAtlasUploads = new List<Texture2D>(8);
        private static int s_AtlasUploadBatchDepth;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAtlasUploadBatchState()
        {
            s_PendingAtlasUploads.Clear();
            s_AtlasUploadBatchDepth = 0;
        }

        internal static void BeginAtlasUploadBatch()
        {
            s_AtlasUploadBatchDepth++;
        }

        internal static void EndAtlasUploadBatch()
        {
            if (s_AtlasUploadBatchDepth <= 0)
            {
                s_AtlasUploadBatchDepth = 0;
                return;
            }
            s_AtlasUploadBatchDepth--;
            if (s_AtlasUploadBatchDepth == 0 && s_PendingAtlasUploads.Count > 0)
            {
                try
                {
                    for (int i = 0; i < s_PendingAtlasUploads.Count; i++)
                    {
                        Texture2D tex = s_PendingAtlasUploads[i];
                        if (tex != null && tex.isReadable)
                            tex.Apply(false, false);
                    }
                }
                finally
                {
                    s_PendingAtlasUploads.Clear();
                }
            }
        }

        public FontAssetCreationSettings creationSettings { get => m_CreationSettings; set => m_CreationSettings = value; }
        public Font sourceFontFile { get => m_SourceFontFile; internal set => m_SourceFontFile = value; }
        public AtlasPopulationMode atlasPopulationMode
        {
            get => m_AtlasPopulationMode;
            set
            {
                if (m_AtlasPopulationMode != value)
                {
                    m_AtlasPopulationMode = value;
                    if (value == AtlasPopulationMode.Dynamic)
                        m_MissingUnicodes?.Clear();
                }
            }
        }
        public List<Glyph> glyphTable { get => m_GlyphTable; internal set => m_GlyphTable = value; }
        public Dictionary<uint, Glyph> glyphLookupTable
        {
            get { if (!m_LookupInitialized) ReadFontAssetDefinition(); return m_GlyphLookupDictionary; }
        }
        public List<TMP_Character> characterTable { get => m_CharacterTable; internal set => m_CharacterTable = value; }
        public Dictionary<uint, TMP_Character> characterLookupTable
        {
            get { if (!m_LookupInitialized) ReadFontAssetDefinition(); return m_CharacterLookupDictionary; }
        }
        public Texture2D atlasTexture
        {
            get
            {
                if (m_AtlasTextures != null && m_AtlasTextures.Length > 0 && m_AtlasTextures[0] != null)
                    return m_AtlasTextures[0];
                return atlas;
            }
        }
        public Texture2D[] atlasTextures { get => m_AtlasTextures; set => m_AtlasTextures = value; }
        public int atlasTextureCount => m_AtlasTextures != null ? m_AtlasTextures.Length : 0;

        internal Texture2D GetAtlasTexture(int atlasIndex)
        {
            if (m_AtlasTextures != null && m_AtlasTextures.Length > 0)
            {
                if ((uint)atlasIndex < (uint)m_AtlasTextures.Length)
                {
                    Texture2D tex = m_AtlasTextures[atlasIndex];
                    if (tex != null)
                        return tex;
                }
                if (m_AtlasTextures[0] != null)
                    return m_AtlasTextures[0];
            }
            return atlas;
        }

        private Texture2D GetActivePackingAtlas(out int activeAtlasIndex)
        {
            if (m_AtlasTextures != null && m_AtlasTextures.Length > 0)
            {
                activeAtlasIndex = Mathf.Clamp(m_AtlasTextureIndex, 0, m_AtlasTextures.Length - 1);
                Texture2D tex = m_AtlasTextures[activeAtlasIndex];
                if (tex != null)
                    return tex;
                if (m_AtlasTextures[0] != null)
                {
                    activeAtlasIndex = 0;
                    return m_AtlasTextures[0];
                }
            }
            activeAtlasIndex = 0;
            return atlas;
        }
        public bool isMultiAtlasTexturesEnabled { get => m_IsMultiAtlasTexturesEnabled; set => m_IsMultiAtlasTexturesEnabled = value; }
        public bool getFontFeatures { get => m_GetFontFeatures; set => m_GetFontFeatures = value; }
        public bool clearDynamicDataOnBuild { get => m_ClearDynamicDataOnBuild; set => m_ClearDynamicDataOnBuild = value; }
        public int atlasWidth { get => m_AtlasWidth; internal set => m_AtlasWidth = value; }
        public int atlasHeight { get => m_AtlasHeight; internal set => m_AtlasHeight = value; }
        public int atlasPadding { get => m_AtlasPadding; internal set => m_AtlasPadding = value; }
        public GlyphRenderMode atlasRenderMode { get => m_AtlasRenderMode; internal set => m_AtlasRenderMode = value; }
        public TMP_FontFeatureTable fontFeatureTable { get => m_FontFeatureTable; internal set => m_FontFeatureTable = value; }
        public List<TMP_FontAsset> fallbackFontAssetTable { get => m_FallbackFontAssetTable; set => m_FallbackFontAssetTable = value; }
        public TMP_FontWeightPair[] fontWeightTable => m_FontWeightTable;

        internal TMP_FontAsset GetTypefaceForWeight(FontStyles fontStyle, FontWeight fontWeight)
        {
            FontWeight effectiveWeight = (fontStyle & FontStyles.Bold) != 0 ? FontWeight.Bold : fontWeight;
            int idx = (int)effectiveWeight / 100;
            bool isItalic = (fontStyle & FontStyles.Italic) != 0;

            if (m_FontWeightTable != null && (uint)idx < (uint)m_FontWeightTable.Length)
            {
                var pair = m_FontWeightTable[idx];
                var candidate = isItalic
                    ? (pair.italicTypeface ?? (effectiveWeight != FontWeight.Regular ? pair.regularTypeface : null))
                    : pair.regularTypeface;
                if (candidate != null)
                    return candidate;
            }
            if (fontWeights != null && (uint)idx < (uint)fontWeights.Length)
            {
                var pair = fontWeights[idx];
                var candidate = isItalic
                    ? (pair.italicTypeface ?? (effectiveWeight != FontWeight.Regular ? pair.regularTypeface : null))
                    : pair.regularTypeface;
                if (candidate != null)
                    return candidate;
            }
            return null;
        }

        [Obsolete("The fontInfo property and underlying type is now obsolete. Please use the faceInfo property and FaceInfo type instead.")]
        public FaceInfo_Legacy fontInfo => m_fontInfo;
        [Obsolete("The characterDictionary property is now obsolete. Please use the characterLookupTable property instead.")]
        public Dictionary<int, TMP_Glyph> characterDictionary => null;
        [Obsolete("The kerningDictionary property is now obsolete. Please use the fontFeatureTable.glyphPairAdjustmentRecordLookupDictionary property instead.")]
        public Dictionary<int, KerningPair> kerningDictionary => null;
        [Obsolete("The kerningInfo property is now obsolete. Please use the fontFeatureTable property instead.")]
        public KerningTable kerningInfo => m_KerningTable;

        public static TMP_FontAsset CreateFontAsset(Font font)
        {
            return CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        }

        public static TMP_FontAsset CreateFontAsset(
            Font font,
            int samplingPointSize,
            int atlasPadding,
            GlyphRenderMode renderMode,
            int atlasWidth,
            int atlasHeight,
            AtlasPopulationMode atlasPopulationMode = AtlasPopulationMode.Dynamic,
            bool enableMultiAtlasSupport = true)
        {
            if (font == null)
                return null;

            FontEngine.InitializeFontEngine();
            FontEngineError err = FontEngine.LoadFontFace(font, samplingPointSize);
            if (err != FontEngineError.Success)
            {
                Debug.LogWarning($"Unable to load font face for '{font.name}': {err}");
                return null;
            }

            FaceInfo fi = FontEngine.GetFaceInfo();
            if (fi.pointSize <= 0) fi.pointSize = samplingPointSize;
            if (fi.scale <= 0f) fi.scale = 1f;
            if (fi.lineHeight <= 0f) fi.lineHeight = samplingPointSize * 1.2f;
            if (fi.ascentLine <= 0f) fi.ascentLine = samplingPointSize * 0.85f;
            if (fi.descentLine >= 0f) fi.descentLine = -samplingPointSize * 0.25f;

            var fa = ScriptableObject.CreateInstance<TMP_FontAsset>();
            fa.name = font.name + " SDF";
            fa.m_Version = "1.1.0";
            fa.m_SourceFontFile = font;
            fa.m_FaceInfo = fi;
            fa.m_AtlasPopulationMode = atlasPopulationMode;
            fa.m_AtlasWidth = Mathf.Max(64, atlasWidth);
            fa.m_AtlasHeight = Mathf.Max(64, atlasHeight);
            fa.m_AtlasPadding = Mathf.Max(1, atlasPadding);
            fa.m_AtlasRenderMode = renderMode;
            fa.m_IsMultiAtlasTexturesEnabled = enableMultiAtlasSupport;
            fa.m_ClearDynamicDataOnBuild = TMP_Settings.clearDynamicDataOnBuild;
            fa.m_GlyphTable = new List<Glyph>();
            fa.m_CharacterTable = new List<TMP_Character>();
            fa.m_UsedGlyphRects = new List<GlyphRect>();
            fa.m_FreeGlyphRects = new List<GlyphRect> { new GlyphRect(0, 0, fa.m_AtlasWidth - 1, fa.m_AtlasHeight - 1) };
            fa.m_FontFeatureTable = new TMP_FontFeatureTable();
            fa.m_FallbackFontAssetTable = new List<TMP_FontAsset>();
            fa.hashCode = TMP_TextUtilities.GetSimpleHashCode(fa.name);

            var tex = CreateBlankAtlasTexture(fa.m_AtlasWidth, fa.m_AtlasHeight, renderMode, fa.name + " Atlas", applyNow: true);
            fa.m_AtlasTextures = new[] { tex };
            fa.atlas = tex;
            fa.m_AtlasTextureIndex = 0;

            InitializeRuntimeMaterial(fa, tex);

            fa.m_FaceLoaded = true;
            fa.ReadFontAssetDefinition();
            return fa;
        }

        private static TextureFormat GetAtlasTextureFormat(GlyphRenderMode renderMode)
        {
            return (renderMode == GlyphRenderMode.COLOR || renderMode == GlyphRenderMode.COLOR_HINTED)
                ? TextureFormat.RGBA32
                : TextureFormat.Alpha8;
        }

        private static Texture2D CreateBlankAtlasTexture(int width, int height, GlyphRenderMode renderMode, string textureName, bool applyNow)
        {
            var tex = new Texture2D(width, height, GetAtlasTextureFormat(renderMode), false)
            {
                name = textureName
            };
            FontEngine.ResetAtlasTexture(tex);
            if (applyNow)
                tex.Apply(false, false);
            return tex;
        }

        private void SyncPrimaryMaterialAtlas(Texture2D primaryTex, bool setMainTexIfMissing)
        {
            if (m_Material == null || primaryTex == null)
                return;
            ShaderUtilities.GetShaderPropertyIDs();
            if (setMainTexIfMissing && m_Material.HasProperty(ShaderUtilities.ID_MainTex) && m_Material.GetTexture(ShaderUtilities.ID_MainTex) == null)
                m_Material.SetTexture(ShaderUtilities.ID_MainTex, primaryTex);
            if (m_Material.HasProperty(ShaderUtilities.ID_TextureWidth))
                m_Material.SetFloat(ShaderUtilities.ID_TextureWidth, primaryTex.width);
            if (m_Material.HasProperty(ShaderUtilities.ID_TextureHeight))
                m_Material.SetFloat(ShaderUtilities.ID_TextureHeight, primaryTex.height);
        }

        private static void MarkAtlasDirty(Texture2D tex)
        {
            if (tex == null || !tex.isReadable)
                return;
            if (s_AtlasUploadBatchDepth > 0)
            {
                for (int i = 0; i < s_PendingAtlasUploads.Count; i++)
                {
                    if (ReferenceEquals(s_PendingAtlasUploads[i], tex))
                        return;
                }
                s_PendingAtlasUploads.Add(tex);
            }
            else
            {
                tex.Apply(false, false);
            }
        }

        private static void InitializeRuntimeMaterial(TMP_FontAsset fa, Texture2D tex)
        {
            Shader shader = Shader.Find("TextMeshPro/Mobile/Distance Field")
                            ?? Shader.Find("TextMeshPro/Distance Field")
                            ?? Canvas.GetDefaultCanvasMaterial()?.shader
                            ?? Shader.Find("UI/Default")
                            ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                var mat = new Material(shader);
                mat.name = fa.name + " Material";
                ShaderUtilities.GetShaderPropertyIDs();
                if (mat.HasProperty(ShaderUtilities.ID_MainTex)) mat.SetTexture(ShaderUtilities.ID_MainTex, tex);
                if (mat.HasProperty(ShaderUtilities.ID_TextureWidth)) mat.SetFloat(ShaderUtilities.ID_TextureWidth, fa.m_AtlasWidth);
                if (mat.HasProperty(ShaderUtilities.ID_TextureHeight)) mat.SetFloat(ShaderUtilities.ID_TextureHeight, fa.m_AtlasHeight);
                if (mat.HasProperty(ShaderUtilities.ID_GradientScale)) mat.SetFloat(ShaderUtilities.ID_GradientScale, fa.m_AtlasPadding + 1);
                if (mat.HasProperty(ShaderUtilities.ID_WeightNormal)) mat.SetFloat(ShaderUtilities.ID_WeightNormal, fa.normalStyle);
                if (mat.HasProperty(ShaderUtilities.ID_WeightBold)) mat.SetFloat(ShaderUtilities.ID_WeightBold, fa.boldStyle);
                fa.m_Material = mat;
                fa.materialHashCode = TMP_TextUtilities.GetSimpleHashCode(mat.name);
            }
        }

        public static TMP_FontAsset CreateFontAsset(string familyName, string styleName, int pointSize = 90)
        {
            FontEngine.InitializeFontEngine();
            if (FontEngine.LoadFontFace(familyName, styleName, pointSize) != FontEngineError.Success)
                return null;
            var fa = ScriptableObject.CreateInstance<TMP_FontAsset>();
            fa.name = familyName + " SDF";
            fa.m_Version = "1.1.0";
            fa.m_FaceInfo = FontEngine.GetFaceInfo();
            fa.m_AtlasPopulationMode = AtlasPopulationMode.Dynamic;
            fa.m_AtlasWidth = 1024;
            fa.m_AtlasHeight = 1024;
            fa.m_AtlasPadding = 9;
            fa.m_AtlasRenderMode = GlyphRenderMode.SDFAA;
            fa.m_FreeGlyphRects = new List<GlyphRect> { new GlyphRect(0, 0, 1023, 1023) };
            var tex = CreateBlankAtlasTexture(1024, 1024, GlyphRenderMode.SDFAA, fa.name + " Atlas", applyNow: true);
            fa.m_AtlasTextures = new[] { tex };
            fa.atlas = tex;
            fa.hashCode = TMP_TextUtilities.GetSimpleHashCode(fa.name);
            InitializeRuntimeMaterial(fa, tex);
            fa.m_FaceLoaded = true;
            fa.ReadFontAssetDefinition();
            return fa;
        }

        public static TMP_FontAsset CreateFontAsset(string fontFilePath, int faceIndex, int samplingPointSize, int atlasPadding, GlyphRenderMode renderMode, int atlasWidth, int atlasHeight)
        {
            FontEngine.InitializeFontEngine();
            if (FontEngine.LoadFontFace(fontFilePath, samplingPointSize, faceIndex) != FontEngineError.Success)
                return null;
            var fa = ScriptableObject.CreateInstance<TMP_FontAsset>();
            fa.name = System.IO.Path.GetFileNameWithoutExtension(fontFilePath) + " SDF";
            fa.m_Version = "1.1.0";
            fa.m_SourceFontFilePath = fontFilePath;
            fa.m_FaceInfo = FontEngine.GetFaceInfo();
            fa.m_AtlasPopulationMode = AtlasPopulationMode.Dynamic;
            fa.m_AtlasWidth = Mathf.Max(64, atlasWidth);
            fa.m_AtlasHeight = Mathf.Max(64, atlasHeight);
            fa.m_AtlasPadding = Mathf.Max(1, atlasPadding);
            fa.m_AtlasRenderMode = renderMode;
            fa.m_FreeGlyphRects = new List<GlyphRect> { new GlyphRect(0, 0, fa.m_AtlasWidth - 1, fa.m_AtlasHeight - 1) };
            var tex = CreateBlankAtlasTexture(fa.m_AtlasWidth, fa.m_AtlasHeight, renderMode, fa.name + " Atlas", applyNow: true);
            fa.m_AtlasTextures = new[] { tex };
            fa.atlas = tex;
            fa.hashCode = TMP_TextUtilities.GetSimpleHashCode(fa.name);
            InitializeRuntimeMaterial(fa, tex);
            fa.m_FaceLoaded = true;
            fa.ReadFontAssetDefinition();
            return fa;
        }

        public void ReadFontAssetDefinition()
        {
            if (m_GlyphLookupDictionary == null) m_GlyphLookupDictionary = new Dictionary<uint, Glyph>();
            else m_GlyphLookupDictionary.Clear();

            if (m_CharacterLookupDictionary == null) m_CharacterLookupDictionary = new Dictionary<uint, TMP_Character>();
            else m_CharacterLookupDictionary.Clear();

            Array.Clear(m_AsciiLookup, 0, m_AsciiLookup.Length);

            if (m_GlyphTable != null)
            {
                for (int i = 0; i < m_GlyphTable.Count; i++)
                {
                    var g = m_GlyphTable[i];
                    if (g != null && !m_GlyphLookupDictionary.ContainsKey(g.index))
                        m_GlyphLookupDictionary.Add(g.index, g);
                }
            }

            if (m_CharacterTable != null)
            {
                for (int i = 0; i < m_CharacterTable.Count; i++)
                {
                    var ch = m_CharacterTable[i];
                    if (ch == null) continue;
                    if (ch.glyph == null && m_GlyphLookupDictionary.TryGetValue(ch.glyphIndex, out var g))
                        ch.glyph = g;
                    ch.textAsset = this;
                    if (!m_CharacterLookupDictionary.ContainsKey(ch.unicode))
                        m_CharacterLookupDictionary.Add(ch.unicode, ch);
                    if (ch.unicode < 128u)
                        m_AsciiLookup[ch.unicode] = ch;
                }
            }

            if (m_FontFeatureTable == null)
                m_FontFeatureTable = new TMP_FontFeatureTable();
            ImportLegacyKerningTableIfNeeded();
            m_FontFeatureTable.RebuildGlyphPairLookup();

            m_LookupInitialized = true;
        }

        private void ImportLegacyKerningTableIfNeeded()
        {
            if (m_KerningTable == null || m_KerningTable.kerningPairs == null || m_KerningTable.kerningPairs.Count == 0)
                return;
            if (m_FontFeatureTable.glyphPairAdjustmentRecords != null && m_FontFeatureTable.glyphPairAdjustmentRecords.Count > 0)
                return;

            var pairs = m_KerningTable.kerningPairs;
            for (int i = 0; i < pairs.Count; i++)
            {
                var kp = pairs[i];
                if (kp == null) continue;

                if (!m_CharacterLookupDictionary.TryGetValue(kp.firstGlyph, out var c1))
                    continue;
                uint firstGlyphIdx = c1.glyphIndex;

                if (!m_CharacterLookupDictionary.TryGetValue(kp.secondGlyph, out var c2))
                    continue;
                uint secondGlyphIdx = c2.glyphIndex;

                var fAdj = kp.firstGlyphAdjustments;
                var sAdj = kp.secondGlyphAdjustments;
                bool hasModernAdj = fAdj.xPlacement != 0f || fAdj.yPlacement != 0f || fAdj.xAdvance != 0f || fAdj.yAdvance != 0f ||
                                    sAdj.xPlacement != 0f || sAdj.yPlacement != 0f || sAdj.xAdvance != 0f || sAdj.yAdvance != 0f;

                var firstVal = hasModernAdj
                    ? new GlyphValueRecord(fAdj.xPlacement, fAdj.yPlacement, fAdj.xAdvance, fAdj.yAdvance)
                    : new GlyphValueRecord(0f, 0f, kp.xOffset, 0f);
                var secondVal = hasModernAdj
                    ? new GlyphValueRecord(sAdj.xPlacement, sAdj.yPlacement, sAdj.xAdvance, sAdj.yAdvance)
                    : default;

                var rec = new GlyphPairAdjustmentRecord(
                    new GlyphAdjustmentRecord(firstGlyphIdx, firstVal),
                    new GlyphAdjustmentRecord(secondGlyphIdx, secondVal));
                m_FontFeatureTable.TryAddGlyphPairAdjustmentRecord(rec);
            }
        }

        private void FetchFontFeaturesForGlyphs(List<uint> glyphIndices)
        {
            if (glyphIndices == null || glyphIndices.Count == 0)
                return;
            if (!EnsureFaceLoaded())
                return;

            var pairs = FontEngine.GetPairAdjustmentRecords(glyphIndices);
            if (pairs == null || pairs.Length == 0)
                return;

            if (m_FontFeatureTable == null)
                m_FontFeatureTable = new TMP_FontFeatureTable();

            float emScale = m_FaceInfo.unitsPerEM > 0 ? (float)m_FaceInfo.pointSize / m_FaceInfo.unitsPerEM : 1f;
            for (int i = 0; i < pairs.Length; i++)
            {
                var rec = pairs[i];
                uint firstIdx = rec.firstAdjustmentRecord.glyphIndex;
                uint secondIdx = rec.secondAdjustmentRecord.glyphIndex;
                if (firstIdx == 0u && secondIdx == 0u)
                    break;

                var fVal = rec.firstAdjustmentRecord.glyphValueRecord;
                var sVal = rec.secondAdjustmentRecord.glyphValueRecord;
                var scaledFirst = new GlyphAdjustmentRecord(firstIdx, new GlyphValueRecord(
                    fVal.xPlacement * emScale,
                    fVal.yPlacement * emScale,
                    fVal.xAdvance * emScale,
                    fVal.yAdvance * emScale));
                var scaledSecond = new GlyphAdjustmentRecord(secondIdx, new GlyphValueRecord(
                    sVal.xPlacement * emScale,
                    sVal.yPlacement * emScale,
                    sVal.xAdvance * emScale,
                    sVal.yAdvance * emScale));
                var scaled = new GlyphPairAdjustmentRecord(scaledFirst, scaledSecond)
                {
                    featureLookupFlags = rec.featureLookupFlags
                };
                m_FontFeatureTable.TryAddGlyphPairAdjustmentRecord(scaled);
            }
        }

        private bool EnsureFaceLoaded()
        {
            if (m_AtlasPopulationMode != AtlasPopulationMode.Dynamic)
                return false;
            int size = m_FaceInfo.pointSize > 0f ? (int)m_FaceInfo.pointSize : 36;
            if (m_SourceFontFile != null)
                return FontEngine.LoadFontFace(m_SourceFontFile, size) == FontEngineError.Success;
            if (!string.IsNullOrEmpty(m_SourceFontFilePath))
                return FontEngine.LoadFontFace(m_SourceFontFilePath, size, m_FaceInfo.faceIndex) == FontEngineError.Success;
            return m_FaceLoaded;
        }

        internal bool TryGetOrAddCharacterFast(uint unicode, out TMP_Character character)
        {
            if (!m_LookupInitialized)
                ReadFontAssetDefinition();

            if (unicode < 128u)
            {
                character = m_AsciiLookup[unicode];
                if (character != null)
                    return true;
            }
            else if (m_CharacterLookupDictionary.TryGetValue(unicode, out character))
            {
                return true;
            }

            if (m_MissingUnicodes != null && m_MissingUnicodes.Contains(unicode))
            {
                character = null;
                return false;
            }

            if (m_AtlasPopulationMode == AtlasPopulationMode.Dynamic && TryAddCharacterInternal(unicode, out character, m_GetFontFeatures))
                return true;

            if (m_MissingUnicodes == null) m_MissingUnicodes = new HashSet<uint>();
            m_MissingUnicodes.Add(unicode);
            character = null;
            return false;
        }

        private bool TryAddCharacterInternal(uint unicode, out TMP_Character character, bool fetchFeatures = false, List<uint> batchNewGlyphs = null)
        {
            character = null;
            if (!EnsureFaceLoaded())
                return false;

            if (!FontEngine.TryGetGlyphIndex(unicode, out uint glyphIndex))
                return false;

            Glyph glyph = null;
            if (m_GlyphLookupDictionary.TryGetValue(glyphIndex, out glyph))
            {
                character = new TMP_Character(unicode, this, glyph);
                RegisterCharacter(character);
                return true;
            }

            Texture2D targetAtlas = GetActivePackingAtlas(out int activeAtlasIndex);
            int packW = Mathf.Max(64, m_AtlasWidth > 0 ? m_AtlasWidth : (targetAtlas != null && targetAtlas.width > 1 ? targetAtlas.width : 1024));
            int packH = Mathf.Max(64, m_AtlasHeight > 0 ? m_AtlasHeight : (targetAtlas != null && targetAtlas.height > 1 ? targetAtlas.height : 1024));
            GlyphRenderMode renderMode = m_AtlasRenderMode == GlyphRenderMode.DEFAULT ? GlyphRenderMode.SDFAA : m_AtlasRenderMode;
            bool targetReinitialized = false;

            if (targetAtlas == null)
            {
                targetAtlas = CreateBlankAtlasTexture(packW, packH, renderMode, name + " Atlas", applyNow: false);
                m_AtlasTextures = new[] { targetAtlas };
                atlas = targetAtlas;
                m_AtlasTextureIndex = 0;
                activeAtlasIndex = 0;
                if (m_UsedGlyphRects == null) m_UsedGlyphRects = new List<GlyphRect>();
                else m_UsedGlyphRects.Clear();
                if (m_FreeGlyphRects == null) m_FreeGlyphRects = new List<GlyphRect>();
                else m_FreeGlyphRects.Clear();
                m_FreeGlyphRects.Add(new GlyphRect(0, 0, packW - 1, packH - 1));
                SyncPrimaryMaterialAtlas(targetAtlas, setMainTexIfMissing: true);
                targetReinitialized = true;
            }
            else if ((targetAtlas.width <= 1 || targetAtlas.height <= 1) && targetAtlas.isReadable)
            {
                // Dynamic font assets serialized with ClearDynamicDataOnBuild store a 1x1 placeholder atlas.
                // Reinitialize in-place so existing material _MainTex bindings stay intact without spawning an overflow atlas.
                if (targetAtlas.Reinitialize(packW, packH))
                {
                    FontEngine.ResetAtlasTexture(targetAtlas);
                    if (m_UsedGlyphRects == null) m_UsedGlyphRects = new List<GlyphRect>();
                    else m_UsedGlyphRects.Clear();
                    if (m_FreeGlyphRects == null) m_FreeGlyphRects = new List<GlyphRect>();
                    else m_FreeGlyphRects.Clear();
                    m_FreeGlyphRects.Add(new GlyphRect(0, 0, packW - 1, packH - 1));
                    if (activeAtlasIndex == 0)
                        SyncPrimaryMaterialAtlas(targetAtlas, setMainTexIfMissing: true);
                    targetReinitialized = true;
                }
            }

            bool added = false;
            Texture2D packedAtlas = null;
            if (targetAtlas != null)
            {
                if (m_UsedGlyphRects == null)
                    m_UsedGlyphRects = new List<GlyphRect>();
                if (m_FreeGlyphRects == null)
                    m_FreeGlyphRects = new List<GlyphRect> { new GlyphRect(0, 0, packW - 1, packH - 1) };
                else if (m_FreeGlyphRects.Count == 0 && m_UsedGlyphRects.Count == 0)
                    m_FreeGlyphRects.Add(new GlyphRect(0, 0, packW - 1, packH - 1));

                if (targetAtlas.isReadable)
                {
                    added = FontEngine.TryAddGlyphToTexture(
                        glyphIndex,
                        Mathf.Max(1, m_AtlasPadding),
                        GlyphPackingMode.BestShortSideFit,
                        m_FreeGlyphRects,
                        m_UsedGlyphRects,
                        renderMode,
                        targetAtlas,
                        out glyph);
                }

                if (added && glyph != null)
                {
                    packedAtlas = targetAtlas;
                }
                else if (!added && m_IsMultiAtlasTexturesEnabled)
                {
                    int candidateIndex;
                    Texture2D candidateAtlas;
                    bool createdNewAtlas = false;

                    if (m_AtlasTextures != null && activeAtlasIndex + 1 < m_AtlasTextures.Length &&
                        m_AtlasTextures[activeAtlasIndex + 1] != null && m_AtlasTextures[activeAtlasIndex + 1].isReadable)
                    {
                        candidateIndex = activeAtlasIndex + 1;
                        candidateAtlas = m_AtlasTextures[candidateIndex];
                        if (candidateAtlas.width <= 1 || candidateAtlas.height <= 1)
                        {
                            if (candidateAtlas.Reinitialize(packW, packH))
                                FontEngine.ResetAtlasTexture(candidateAtlas);
                        }
                    }
                    else
                    {
                        candidateIndex = (m_AtlasTextures != null && m_AtlasTextures.Length > 0)
                            ? m_AtlasTextures.Length
                            : (targetAtlas != null ? 1 : 0);
                        candidateAtlas = CreateBlankAtlasTexture(packW, packH, renderMode, name + " Atlas " + candidateIndex, applyNow: false);
                        createdNewAtlas = true;
                    }

                    var nextFreeRects = new List<GlyphRect> { new GlyphRect(0, 0, packW - 1, packH - 1) };
                    var nextUsedRects = new List<GlyphRect>();

                    added = FontEngine.TryAddGlyphToTexture(
                        glyphIndex,
                        Mathf.Max(1, m_AtlasPadding),
                        GlyphPackingMode.BestShortSideFit,
                        nextFreeRects,
                        nextUsedRects,
                        renderMode,
                        candidateAtlas,
                        out glyph);

                    if (added && glyph != null)
                    {
                        if (createdNewAtlas)
                        {
                            if (m_AtlasTextures == null || m_AtlasTextures.Length == 0)
                            {
                                m_AtlasTextures = targetAtlas != null ? new[] { targetAtlas, candidateAtlas } : new[] { candidateAtlas };
                                candidateIndex = m_AtlasTextures.Length - 1;
                            }
                            else
                            {
                                Array.Resize(ref m_AtlasTextures, candidateIndex + 1);
                                m_AtlasTextures[candidateIndex] = candidateAtlas;
                            }
                        }
                        m_AtlasTextureIndex = candidateIndex;
                        activeAtlasIndex = candidateIndex;
                        m_FreeGlyphRects = nextFreeRects;
                        m_UsedGlyphRects = nextUsedRects;
                        packedAtlas = candidateAtlas;
                    }
                    else if (createdNewAtlas)
                    {
                        DestroyImmediate(candidateAtlas);
                    }
                }

                bool uploadedTarget = false;
                if (added && glyph != null)
                {
                    bool hasGlyphPixels = glyph.glyphRect.width > 0 && glyph.glyphRect.height > 0;
                    glyph.atlasIndex = hasGlyphPixels ? activeAtlasIndex : 0;
                    if (hasGlyphPixels && packedAtlas != null)
                    {
                        MarkAtlasDirty(packedAtlas);
                        uploadedTarget = ReferenceEquals(packedAtlas, targetAtlas);
                    }
                }
                if (targetReinitialized && !uploadedTarget)
                    MarkAtlasDirty(targetAtlas);
            }

            if (!added || glyph == null)
            {
                if (!FontEngine.TryGetGlyphWithUnicodeValue(unicode, GlyphLoadFlags.LOAD_DEFAULT, out glyph) || glyph == null)
                    return false;
            }

            m_GlyphTable.Add(glyph);
            m_GlyphLookupDictionary[glyph.index] = glyph;
            character = new TMP_Character(unicode, this, glyph);
            RegisterCharacter(character);

            if (batchNewGlyphs != null)
            {
                batchNewGlyphs.Add(glyph.index);
            }
            else if (fetchFeatures)
            {
                m_ScratchNewGlyphIndices.Clear();
                m_ScratchNewGlyphIndices.Add(glyph.index);
                FetchFontFeaturesForGlyphs(m_ScratchNewGlyphIndices);
                m_ScratchNewGlyphIndices.Clear();
            }

            return true;
        }

        private void RegisterCharacter(TMP_Character ch)
        {
            m_CharacterTable.Add(ch);
            m_CharacterLookupDictionary[ch.unicode] = ch;
            if (ch.unicode < 128u)
                m_AsciiLookup[ch.unicode] = ch;
        }

        private static readonly HashSet<int> s_VisitedFallbackFonts = new HashSet<int>();

        internal bool TryGetOrAddCharacterWithFallback(uint unicode, out TMP_Character character)
        {
            if (TryGetOrAddCharacterFast(unicode, out character))
                return true;

            if ((m_FallbackFontAssetTable == null || m_FallbackFontAssetTable.Count == 0) &&
                (TMP_Settings.fallbackFontAssets == null || TMP_Settings.fallbackFontAssets.Count == 0))
            {
                character = null;
                return false;
            }

            s_VisitedFallbackFonts.Clear();
            s_VisitedFallbackFonts.Add(instanceID);

            if (SearchFallbackListForChar(m_FallbackFontAssetTable, unicode, out character))
                return true;
            if (SearchFallbackListForChar(TMP_Settings.fallbackFontAssets, unicode, out character))
                return true;

            character = null;
            return false;
        }

        private static bool SearchFallbackListForChar(List<TMP_FontAsset> list, uint unicode, out TMP_Character character)
        {
            character = null;
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
            {
                var fb = list[i];
                if (fb == null || !s_VisitedFallbackFonts.Add(fb.instanceID)) continue;
                if (fb.TryGetOrAddCharacterFast(unicode, out character))
                    return true;
                if (SearchFallbackListForChar(fb.m_FallbackFontAssetTable, unicode, out character))
                    return true;
            }
            return false;
        }

        public bool HasCharacter(int character) => HasCharacter((char)character, false, false);

        public bool HasCharacter(char character, bool searchFallbacks = false, bool tryAddCharacter = false)
        {
            if (!m_LookupInitialized)
                ReadFontAssetDefinition();

            uint u = character;
            if (u < 128u && m_AsciiLookup[u] != null)
                return true;
            if (m_CharacterLookupDictionary.ContainsKey(u))
                return true;

            if (tryAddCharacter && m_AtlasPopulationMode == AtlasPopulationMode.Dynamic)
            {
                if (TryAddCharacterInternal(u, out _, m_GetFontFeatures))
                    return true;
            }

            if (searchFallbacks)
            {
                s_VisitedFallbackFonts.Clear();
                s_VisitedFallbackFonts.Add(instanceID);
                return HasCharacterInFallbacks(m_FallbackFontAssetTable, character, tryAddCharacter) ||
                       HasCharacterInFallbacks(TMP_Settings.fallbackFontAssets, character, tryAddCharacter);
            }
            return false;
        }

        private static bool HasCharacterInFallbacks(List<TMP_FontAsset> list, char character, bool tryAddCharacter)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
            {
                var fb = list[i];
                if (fb == null || !s_VisitedFallbackFonts.Add(fb.instanceID)) continue;
                if (fb.HasCharacter(character, false, tryAddCharacter))
                    return true;
                if (HasCharacterInFallbacks(fb.m_FallbackFontAssetTable, character, tryAddCharacter))
                    return true;
            }
            return false;
        }

        public bool HasCharacters(string text, out List<char> missingCharacters)
        {
            missingCharacters = new List<char>();
            if (string.IsNullOrEmpty(text)) return true;
            for (int i = 0; i < text.Length; i++)
            {
                if (!HasCharacter(text[i]))
                    missingCharacters.Add(text[i]);
            }
            return missingCharacters.Count == 0;
        }

        public bool HasCharacters(string text, out uint[] missingCharacters, bool searchFallbacks = false, bool tryAddCharacter = false)
        {
            var missing = new List<uint>();
            if (!string.IsNullOrEmpty(text))
            {
                for (int i = 0; i < text.Length; i++)
                {
                    if (!HasCharacter(text[i], searchFallbacks, tryAddCharacter))
                        missing.Add(text[i]);
                }
            }
            missingCharacters = missing.ToArray();
            return missing.Count == 0;
        }

        public bool HasCharacters(string text)
        {
            if (string.IsNullOrEmpty(text)) return true;
            for (int i = 0; i < text.Length; i++)
                if (!HasCharacter(text[i]))
                    return false;
            return true;
        }

        public bool TryAddCharacters(uint[] unicodes, bool includeFontFeatures = false)
        {
            return TryAddCharacters(unicodes, out _, includeFontFeatures);
        }

        public bool TryAddCharacters(uint[] unicodes, out uint[] missingUnicodes, bool includeFontFeatures = false)
        {
            if (!m_LookupInitialized)
                ReadFontAssetDefinition();

            var missing = new List<uint>();
            bool wantFeatures = includeFontFeatures;
            m_ScratchNewGlyphIndices.Clear();
            BeginAtlasUploadBatch();
            try
            {
                if (unicodes != null)
                {
                    for (int i = 0; i < unicodes.Length; i++)
                    {
                        uint u = unicodes[i];
                        if ((u < 128u && m_AsciiLookup[u] != null) || m_CharacterLookupDictionary.ContainsKey(u))
                            continue;
                        if (m_AtlasPopulationMode == AtlasPopulationMode.Dynamic &&
                            TryAddCharacterInternal(u, out _, false, wantFeatures ? m_ScratchNewGlyphIndices : null))
                            continue;
                        missing.Add(u);
                    }
                }
                if (wantFeatures && m_ScratchNewGlyphIndices.Count > 0)
                    FetchFontFeaturesForGlyphs(m_ScratchNewGlyphIndices);
            }
            finally
            {
                m_ScratchNewGlyphIndices.Clear();
                EndAtlasUploadBatch();
            }
            missingUnicodes = missing.ToArray();
            return missing.Count == 0;
        }

        public bool TryAddCharacters(string characters, bool includeFontFeatures = false)
        {
            return TryAddCharacters(characters, out _, includeFontFeatures);
        }

        public bool TryAddCharacters(string characters, out string missingCharacters, bool includeFontFeatures = false)
        {
            if (string.IsNullOrEmpty(characters))
            {
                missingCharacters = string.Empty;
                return true;
            }
            if (!m_LookupInitialized)
                ReadFontAssetDefinition();

            var sb = new System.Text.StringBuilder();
            bool wantFeatures = includeFontFeatures;
            m_ScratchNewGlyphIndices.Clear();
            BeginAtlasUploadBatch();
            try
            {
                for (int i = 0; i < characters.Length; i++)
                {
                    uint u = characters[i];
                    if ((u < 128u && m_AsciiLookup[u] != null) || m_CharacterLookupDictionary.ContainsKey(u))
                        continue;
                    if (m_AtlasPopulationMode == AtlasPopulationMode.Dynamic &&
                        TryAddCharacterInternal(u, out _, false, wantFeatures ? m_ScratchNewGlyphIndices : null))
                        continue;
                    sb.Append(characters[i]);
                }
                if (wantFeatures && m_ScratchNewGlyphIndices.Count > 0)
                    FetchFontFeaturesForGlyphs(m_ScratchNewGlyphIndices);
            }
            finally
            {
                m_ScratchNewGlyphIndices.Clear();
                EndAtlasUploadBatch();
            }
            missingCharacters = sb.ToString();
            return sb.Length == 0;
        }

        public static string GetCharacters(TMP_FontAsset fontAsset)
        {
            if (fontAsset == null || fontAsset.m_CharacterTable == null) return string.Empty;
            var sb = new System.Text.StringBuilder(fontAsset.m_CharacterTable.Count);
            for (int i = 0; i < fontAsset.m_CharacterTable.Count; i++)
                sb.Append((char)fontAsset.m_CharacterTable[i].unicode);
            return sb.ToString();
        }

        public static int[] GetCharactersArray(TMP_FontAsset fontAsset)
        {
            if (fontAsset == null || fontAsset.m_CharacterTable == null) return Array.Empty<int>();
            int[] arr = new int[fontAsset.m_CharacterTable.Count];
            for (int i = 0; i < arr.Length; i++)
                arr[i] = (int)fontAsset.m_CharacterTable[i].unicode;
            return arr;
        }

        public void ClearFontAssetData(bool setAtlasSizeToZero = false)
        {
            m_GlyphTable?.Clear();
            m_CharacterTable?.Clear();
            m_GlyphLookupDictionary?.Clear();
            m_CharacterLookupDictionary?.Clear();
            m_MissingUnicodes?.Clear();
            m_FontFeatureTable?.glyphPairAdjustmentRecords?.Clear();
            m_FontFeatureTable?.ClearLookup();
            Array.Clear(m_AsciiLookup, 0, m_AsciiLookup.Length);
            m_UsedGlyphRects?.Clear();
            m_AtlasTextureIndex = 0;
            if (m_AtlasTextures != null && m_AtlasTextures.Length > 1)
            {
                for (int i = 1; i < m_AtlasTextures.Length; i++)
                {
                    Texture2D extra = m_AtlasTextures[i];
                    if (extra != null)
                    {
                        TMP_MaterialManager.ReleaseFallbackMaterialsForTexture(extra);
                        if (Application.isPlaying) Destroy(extra);
                        else DestroyImmediate(extra);
                    }
                    m_AtlasTextures[i] = null;
                }
                Array.Resize(ref m_AtlasTextures, 1);
            }
            Texture2D primaryAtlas = (m_AtlasTextures != null && m_AtlasTextures.Length > 0 && m_AtlasTextures[0] != null)
                ? m_AtlasTextures[0]
                : atlas;
            if (primaryAtlas != null && primaryAtlas.isReadable)
            {
                if (setAtlasSizeToZero && (primaryAtlas.width != 1 || primaryAtlas.height != 1))
                    primaryAtlas.Reinitialize(1, 1);
                FontEngine.ResetAtlasTexture(primaryAtlas);
                primaryAtlas.Apply(false, false);
            }
            if (m_FreeGlyphRects != null)
            {
                int resetW = m_AtlasWidth > 0 ? m_AtlasWidth : (primaryAtlas != null ? primaryAtlas.width : 1);
                int resetH = m_AtlasHeight > 0 ? m_AtlasHeight : (primaryAtlas != null ? primaryAtlas.height : 1);
                m_FreeGlyphRects.Clear();
                m_FreeGlyphRects.Add(new GlyphRect(0, 0, Mathf.Max(1, resetW - 1), Mathf.Max(1, resetH - 1)));
            }
            m_LookupInitialized = true;
        }
    }
}
