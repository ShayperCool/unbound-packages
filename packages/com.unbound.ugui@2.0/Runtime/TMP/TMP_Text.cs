// Clean-room Unbound TMP_Text implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.TextCore;
using UnityEngine.UI;

namespace TMPro
{
    public abstract partial class TMP_Text : MaskableGraphic
    {
        [SerializeField] protected bool checkPaddingRequired;
        protected bool isMaskUpdateRequired;
        protected static float k_LargeNegativeFloat = -32767f;
        protected static int k_LargeNegativeInt = -2147483647;
        protected static Vector2 k_LargeNegativeVector2 = new Vector2(-32767f, -32767f);
        protected static float k_LargePositiveFloat = 32767f;
        protected static int k_LargePositiveInt = 2147483647;
        protected static Vector2 k_LargePositiveVector2 = new Vector2(32767f, 32767f);
        [SerializeField] protected List<OTL_FeatureTag> m_ActiveFontFeatures = new List<OTL_FeatureTag> { OTL_FeatureTag.kern };
        protected int m_AutoSizeIterationCount;
        protected int m_AutoSizeMaxIterationCount = 100;
        protected float m_ElementAscender;
        protected float m_ElementDescender;
        protected SpecialCharacter m_Ellipsis;
        protected Quaternion m_FXRotation;
        protected Vector3 m_FXScale;
        protected FontStyles m_FontStyleInternal;
        protected FontWeight m_FontWeightInternal = FontWeight.Regular;
        protected TMP_TextProcessingStack<FontWeight> m_FontWeightStack;
        protected TMP_TextProcessingStack<HighlightState> m_HighlightStateStack;
        [SerializeField] protected HorizontalAlignmentOptions m_HorizontalAlignment = HorizontalAlignmentOptions.Left;
        protected bool m_IsAutoSizePointSizeSet;
        protected bool m_IsDrivenLineSpacing;
        [SerializeField] protected bool m_IsTextObjectScaleStatic;
        protected int m_ItalicAngle;
        protected TMP_TextProcessingStack<int> m_ItalicAngleStack;
        protected int m_LastBaseGlyphIndex;
        protected LayoutElement m_LayoutElement;
        protected float m_PageAscender;
        protected Vector2 m_PreviousPivotPosition;
        protected Vector2 m_PreviousRectTransformSize;
        protected float m_RenderedHeight;
        protected float m_RenderedWidth;
        [SerializeField] protected TMP_StyleSheet m_StyleSheet;
        protected ITextPreprocessor m_TextPreprocessor;
        [SerializeField] protected int m_TextStyleHashCode;
        protected int m_TextStyleStackDepth;
        protected TMP_TextProcessingStack<int>[] m_TextStyleStacks;
        [SerializeField] [FormerlySerializedAs("m_enableWordWrapping")] protected TextWrappingModes m_TextWrappingMode = TextWrappingModes.Normal;
        protected SpecialCharacter m_Underline;
        [SerializeField] protected bool m_VertexBufferAutoSizeReduction;
        [SerializeField] protected VerticalAlignmentOptions m_VerticalAlignment = VerticalAlignmentOptions.Top;
        protected TMP_TextProcessingStack<int> m_actionStack;
        protected bool m_autoSizeTextContainer;
        protected float m_baselineOffset;
        protected TMP_TextProcessingStack<float> m_baselineOffsetStack;
        protected float m_cSpacing;
        protected TMP_TextElement m_cached_TextElement;
        protected float m_charWidthAdjDelta;
        [SerializeField] protected float m_charWidthMaxAdj;
        protected int m_characterCount;
        [SerializeField] protected float m_characterSpacing;
        protected TMP_ColorGradient m_colorGradientPreset;
        protected bool m_colorGradientPresetIsTinted;
        protected TMP_TextProcessingStack<TMP_ColorGradient> m_colorGradientStack;
        [SerializeField] protected ColorMode m_colorMode = ColorMode.FourCornersGradient;
        protected TMP_TextProcessingStack<Color32> m_colorStack;
        protected Vector3 m_currentEnvMapRotation;
        protected TMP_FontAsset m_currentFontAsset;
        protected float m_currentFontSize;
        protected Material m_currentMaterial;
        protected int m_currentMaterialIndex;
        protected TMP_SpriteAsset m_currentSpriteAsset;
        protected TMP_SpriteAsset m_defaultSpriteAsset;
        protected bool m_duoSpace;
        [SerializeField] protected bool m_enableAutoSizing;
        [SerializeField] protected bool m_enableExtraPadding;
        [SerializeField] protected bool m_enableKerning;
        [SerializeField] protected bool m_enableVertexGradient;
        [SerializeField] protected Color32 m_faceColor = new Color32(255, 255, 255, 255);
        protected int m_firstCharacterOfLine;
        protected int m_firstOverflowCharacterIndex = -1;
        protected int m_firstVisibleCharacter;
        protected int m_firstVisibleCharacterOfLine;
        protected float m_flexibleHeight = -1f;
        protected float m_flexibleWidth = -1f;
        [SerializeField] protected TMP_FontAsset m_fontAsset;
        [SerializeField] protected Color m_fontColor = Color.white;
        [SerializeField] protected Color32 m_fontColor32 = new Color32(255, 255, 255, 255);
        [SerializeField] protected VertexGradient m_fontColorGradient = new VertexGradient(Color.white);
        [SerializeField] protected TMP_ColorGradient m_fontColorGradientPreset;
        [SerializeField] protected Material m_fontMaterial;
        [SerializeField] protected Material[] m_fontMaterials;
        protected float m_fontScaleMultiplier = 1f;
        [SerializeField] protected Material[] m_fontSharedMaterials;
        [SerializeField] protected float m_fontSize = 36f;
        [SerializeField] protected float m_fontSizeBase = 36f;
        [SerializeField] protected float m_fontSizeMax = 72f;
        [SerializeField] protected float m_fontSizeMin = 18f;
        [SerializeField] protected FontStyles m_fontStyle = FontStyles.Normal;
        protected TMP_FontStyleStack m_fontStyleStack;
        [SerializeField] protected FontWeight m_fontWeight = FontWeight.Regular;
        [SerializeField] protected VertexSortingOrder m_geometrySortingOrder = VertexSortingOrder.Normal;
        protected bool m_hasEnvMapProperty;
        protected bool m_havePropertiesChanged = true;
        [SerializeField] protected TextureMappingOptions m_horizontalMapping = TextureMappingOptions.Character;
        protected Color32 m_htmlColor = new Color32(255, 255, 255, 255);
        protected bool m_ignoreActiveState;
        protected bool m_ignoreCulling = true;
        protected TMP_TextProcessingStack<float> m_indentStack;
        protected bool m_isAwake;
        protected bool m_isCalculatingPreferredValues;
        protected bool m_isCharacterWrappingEnabled;
        [SerializeField] protected bool m_isCullingEnabled;
        protected bool m_isIgnoringAlignment;
        protected bool m_isLayoutDirty;
        protected bool m_isMaskingEnabled;
        protected bool m_isMaterialDirty;
        protected bool m_isNewPage;
        protected bool m_isNonBreakingSpace;
        [SerializeField] protected bool m_isOrthographic;
        protected bool m_isOverlay;
        protected bool m_isPreferredHeightDirty = true;
        protected bool m_isPreferredWidthDirty = true;
        [SerializeField] protected bool m_isRichText = true;
        [SerializeField] protected bool m_isRightToLeft;
        protected bool m_isSDFShader;
        protected bool m_isTextLayoutPhase;
        protected bool m_isTextTruncated;
        protected bool m_isUsingBold;
        [SerializeField] protected bool m_isUsingLegacyAnimationComponent;
        [SerializeField] protected bool m_isVolumetricText;
        protected int m_lastCharacterOfLine;
        protected int m_lastVisibleCharacterOfLine;
        protected int m_layoutPriority;
        protected float m_lineHeight;
        protected HorizontalAlignmentOptions m_lineJustification;
        protected TMP_TextProcessingStack<HorizontalAlignmentOptions> m_lineJustificationStack;
        protected int m_lineNumber;
        protected float m_lineOffset;
        [SerializeField] protected float m_lineSpacing;
        protected float m_lineSpacingDelta;
        [SerializeField] protected float m_lineSpacingMax;
        protected int m_lineVisibleCharacterCount;
        protected int m_lineVisibleSpaceCount;
        [SerializeField] protected TMP_Text m_linkedTextComponent;
        [SerializeField] protected Vector4 m_margin = Vector4.zero;
        protected float m_marginHeight;
        protected float m_marginLeft;
        protected float m_marginRight;
        protected float m_marginWidth;
        protected static Dictionary<int, int> m_materialReferenceIndexLookup = new Dictionary<int, int>();
        protected static TMP_TextProcessingStack<MaterialReference> m_materialReferenceStack;
        protected static MaterialReference[] m_materialReferences = new MaterialReference[4];
        protected float m_maxCapHeight;
        protected float m_maxFontSize;
        protected float m_maxHeight = -1f;
        protected float m_maxLineAscender;
        protected float m_maxLineDescender;
        protected float m_maxTextAscender;
        protected int m_maxVisibleCharacters = 99999;
        protected int m_maxVisibleLines = 99999;
        protected int m_maxVisibleWords = 99999;
        protected float m_maxWidth = -1f;
        protected Mesh m_mesh;
        protected Extents m_meshExtents;
        protected float m_minFontSize;
        protected float m_minHeight;
        protected float m_minWidth;
        protected float m_monoSpacing;
        protected Color32 m_outlineColor = new Color32(0, 0, 0, 255);
        protected float m_outlineWidth;
        [SerializeField] protected TextOverflowModes m_overflowMode = TextOverflowModes.Overflow;
        [SerializeField] protected bool m_overrideHtmlColors;
        protected float m_padding;
        protected int m_pageNumber;
        [SerializeField] protected int m_pageToDisplay = 1;
        [SerializeField] protected float m_paragraphSpacing;
        [SerializeField] protected bool m_parseCtrlCharacters = true;
        protected float m_preferredHeight;
        protected float m_preferredWidth;
        protected RectTransform m_rectTransform;
        protected TextRenderFlags m_renderMode = TextRenderFlags.Render;
        [SerializeField] protected Material m_sharedMaterial;
        protected TMP_TextProcessingStack<float> m_sizeStack;
        protected float m_spacing;
        protected int m_spriteAnimationID;
        protected TMP_SpriteAnimator m_spriteAnimator;
        [SerializeField] protected TMP_SpriteAsset m_spriteAsset;
        protected Color32 m_spriteColor = new Color32(255, 255, 255, 255);
        protected int m_spriteCount;
        protected int m_spriteIndex;
        protected float m_startOfLineAscender;
        protected float m_startOfLineDescender;
        protected Color32 m_strikethroughColor = new Color32(255, 255, 255, 255);
        protected TMP_TextProcessingStack<Color32> m_strikethroughColorStack;
        protected float m_tabSpacing;
        [SerializeField] protected string m_text = string.Empty;
        [SerializeField] [FormerlySerializedAs("m_lineJustification")] protected TextAlignmentOptions m_textAlignment = TextAlignmentOptions.Converted;
        protected Vector3[] m_textContainerLocalCorners = new Vector3[4];
        protected TMP_TextElementType m_textElementType;
        protected TMP_TextInfo m_textInfo;
        [SerializeField] protected bool m_tintAllSprites;
        protected bool m_tintSprite;
        protected int m_totalCharacterCount;
        protected Transform m_transform;
        protected Color32 m_underlineColor = new Color32(255, 255, 255, 255);
        protected TMP_TextProcessingStack<Color32> m_underlineColorStack;
        [SerializeField] protected bool m_useMaxVisibleDescender = true;
        [SerializeField] protected float m_uvLineOffset;
        [SerializeField] protected TextureMappingOptions m_verticalMapping = TextureMappingOptions.Character;
        protected float m_width = -1f;
        [SerializeField] protected float m_wordSpacing;
        [SerializeField] protected float m_wordWrappingRatios = 0.4f;
        protected float m_xAdvance;
        protected static Color32 s_colorWhite = new Color32(255, 255, 255, 255);
        protected float tag_Indent;
        protected float tag_LineIndent;
        protected bool tag_NoParsing;
        [SerializeField] private protected float m_characterHorizontalScale = 1f;
        [SerializeField] internal TMP_Text parentLinkedComponent;
        [SerializeField] private bool m_EmojiFallbackSupport = true;

        // Clean-room zero-alloc text engine
        internal readonly TMP_TextEngine m_Engine = new TMP_TextEngine();
        private bool m_BufferSyncedFromText;
        private bool m_CharBufferAuthoritative;
        internal int m_ActiveListIndex = -1;
        private float m_LastSdfLossyScale = 1f;
        private bool m_HasBuiltSdfMesh;

        public static event Func<int, string, TMP_FontAsset> OnFontAssetRequest;
        public static event MissingCharacterEventCallback OnMissingCharacter;
        public virtual event Action<TMP_TextInfo> OnPreRenderText;
        public static event Func<int, string, TMP_SpriteAsset> OnSpriteAssetRequest;

        internal static TMP_SpriteAsset InvokeSpriteAssetRequest(int hashCode, string name)
        {
            return OnSpriteAssetRequest != null ? OnSpriteAssetRequest.Invoke(hashCode, name) : null;
        }

        internal void ConvertLegacyAlignmentIfNeeded()
        {
            if (m_textAlignment == TextAlignmentOptions.Converted)
                return;
            int raw = (int)m_textAlignment;
            int h = raw & 0x00FF;
            int v = raw & 0xFF00;
            if (h != 0)
                m_HorizontalAlignment = (HorizontalAlignmentOptions)h;
            if (v != 0)
                m_VerticalAlignment = (VerticalAlignmentOptions)v;
            m_textAlignment = TextAlignmentOptions.Converted;
        }

        public TextAlignmentOptions alignment
        {
            get
            {
                ConvertLegacyAlignmentIfNeeded();
                return (TextAlignmentOptions)((int)m_HorizontalAlignment | (int)m_VerticalAlignment);
            }
            set
            {
                ConvertLegacyAlignmentIfNeeded();
                if (value == TextAlignmentOptions.Converted)
                    return;
                var h = (HorizontalAlignmentOptions)((int)value & 0x00FF);
                var v = (VerticalAlignmentOptions)((int)value & 0xFF00);
                bool changed = false;
                if (h != 0 && m_HorizontalAlignment != h)
                {
                    m_HorizontalAlignment = h;
                    changed = true;
                }
                if (v != 0 && m_VerticalAlignment != v)
                {
                    m_VerticalAlignment = v;
                    changed = true;
                }
                m_textAlignment = TextAlignmentOptions.Converted;
                if (changed)
                {
                    m_havePropertiesChanged = true;
                    SetVerticesDirty();
                }
            }
        }

        public float alpha
        {
            get => m_fontColor.a;
            set { if (m_fontColor.a != value) { m_fontColor.a = value; m_fontColor32 = m_fontColor; m_havePropertiesChanged = true; SetVerticesDirty(); } }
        }

        public virtual bool autoSizeTextContainer { get => m_autoSizeTextContainer; set => m_autoSizeTextContainer = value; }
        public Bounds bounds => GetCompoundBounds();
        public float characterHorizontalScale { get => m_characterHorizontalScale; set { m_characterHorizontalScale = value; m_havePropertiesChanged = true; } }
        public float characterSpacing { get => m_characterSpacing; set { if (m_characterSpacing != value) { m_characterSpacing = value; MarkTextDirty(); } } }
        public float characterWidthAdjustment { get => m_charWidthMaxAdj; set { m_charWidthMaxAdj = value; MarkTextDirty(); } }

        public override Color color
        {
            get => m_fontColor;
            set
            {
                if (m_fontColor == value) return;
                m_fontColor = value;
                m_fontColor32 = value;
                m_havePropertiesChanged = true;
                SetVerticesDirty();
            }
        }

        public VertexGradient colorGradient { get => m_fontColorGradient; set { m_fontColorGradient = value; m_havePropertiesChanged = true; SetVerticesDirty(); } }
        public TMP_ColorGradient colorGradientPreset { get => m_fontColorGradientPreset; set { m_fontColorGradientPreset = value; m_havePropertiesChanged = true; SetVerticesDirty(); } }
        public bool emojiFallbackSupport { get => m_EmojiFallbackSupport; set { m_EmojiFallbackSupport = value; MarkTextDirty(); } }
        public bool enableAutoSizing { get => m_enableAutoSizing; set { if (m_enableAutoSizing != value) { m_enableAutoSizing = value; MarkTextDirty(); } } }
        public bool enableCulling { get => m_isCullingEnabled; set { m_isCullingEnabled = value; SetCulling(); } }
        internal bool IsKerningEnabled()
        {
            if (m_ActiveFontFeatures != null)
            {
                for (int i = 0; i < m_ActiveFontFeatures.Count; i++)
                {
                    if (m_ActiveFontFeatures[i] == OTL_FeatureTag.kern)
                        return true;
                }
                return false;
            }
            return m_enableKerning;
        }

        public bool enableKerning
        {
            get => IsKerningEnabled();
            set
            {
                m_enableKerning = value;
                if (value)
                {
                    if (m_ActiveFontFeatures == null)
                        m_ActiveFontFeatures = new List<OTL_FeatureTag> { OTL_FeatureTag.kern };
                    else if (!IsKerningEnabled())
                        m_ActiveFontFeatures.Add(OTL_FeatureTag.kern);
                }
                else if (m_ActiveFontFeatures != null)
                {
                    for (int i = m_ActiveFontFeatures.Count - 1; i >= 0; i--)
                    {
                        if (m_ActiveFontFeatures[i] == OTL_FeatureTag.kern)
                            m_ActiveFontFeatures.RemoveAt(i);
                    }
                }
                MarkTextDirty();
            }
        }
        public bool enableVertexGradient { get => m_enableVertexGradient; set { m_enableVertexGradient = value; m_havePropertiesChanged = true; SetVerticesDirty(); } }
        [Obsolete("Use textWrappingMode instead.")]
        public bool enableWordWrapping
        {
            get => m_TextWrappingMode == TextWrappingModes.Normal || m_TextWrappingMode == TextWrappingModes.PreserveWhitespace;
            set => textWrappingMode = value ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        }
        public bool extraPadding { get => m_enableExtraPadding; set { m_enableExtraPadding = value; MarkTextDirty(); } }
        public Color32 faceColor { get => m_faceColor; set { m_faceColor = value; SetFaceColor(value); } }
        public int firstOverflowCharacterIndex => m_firstOverflowCharacterIndex;
        public int firstVisibleCharacter { get => m_firstVisibleCharacter; set { m_firstVisibleCharacter = value; m_havePropertiesChanged = true; } }
        public float flexibleHeight => m_flexibleHeight;
        public float flexibleWidth => m_flexibleWidth;

        public TMP_FontAsset font
        {
            get => m_fontAsset;
            set
            {
                if (m_fontAsset == value) return;
                m_fontAsset = value;
                if (m_fontAsset != null && m_fontAsset.material != null)
                    SyncResolvedSharedMaterial(m_fontAsset.material);
                LoadFontAsset();
                MarkTextDirty();
            }
        }

        public List<OTL_FeatureTag> fontFeatures { get => m_ActiveFontFeatures; set { m_ActiveFontFeatures = value; MarkTextDirty(); } }
        public Material fontMaterial { get => GetMaterial(m_sharedMaterial); set { m_fontMaterial = value; SetSharedMaterial(value); } }
        public virtual Material[] fontMaterials { get => GetMaterials(m_fontSharedMaterials); set => SetSharedMaterials(value); }
        public virtual Material fontSharedMaterial { get => m_sharedMaterial ?? (m_fontAsset != null ? m_fontAsset.material : null); set { SetSharedMaterial(value); } }
        public virtual Material[] fontSharedMaterials { get => GetSharedMaterials(); set => SetSharedMaterials(value); }

        public float fontSize
        {
            get => m_fontSize;
            set
            {
                if (m_fontSize == value) return;
                m_fontSize = value;
                m_fontSizeBase = value;
                MarkTextDirty();
            }
        }

        public float fontSizeMax { get => m_fontSizeMax; set { m_fontSizeMax = value; MarkTextDirty(); } }
        public float fontSizeMin { get => m_fontSizeMin; set { m_fontSizeMin = value; MarkTextDirty(); } }
        public FontStyles fontStyle { get => m_fontStyle; set { m_fontStyle = value; MarkTextDirty(); } }
        public FontWeight fontWeight { get => m_fontWeight; set { m_fontWeight = value; MarkTextDirty(); } }
        public VertexSortingOrder geometrySortingOrder { get => m_geometrySortingOrder; set { m_geometrySortingOrder = value; MarkTextDirty(); } }
        public bool havePropertiesChanged { get => m_havePropertiesChanged; set { m_havePropertiesChanged = value; } }
        public HorizontalAlignmentOptions horizontalAlignment
        {
            get
            {
                ConvertLegacyAlignmentIfNeeded();
                return m_HorizontalAlignment;
            }
            set
            {
                ConvertLegacyAlignmentIfNeeded();
                if (m_HorizontalAlignment != value)
                {
                    m_HorizontalAlignment = value;
                    m_textAlignment = TextAlignmentOptions.Converted;
                    MarkTextDirty();
                }
            }
        }
        public TextureMappingOptions horizontalMapping { get => m_horizontalMapping; set { m_horizontalMapping = value; MarkTextDirty(); } }
        public bool ignoreVisibility { get => m_ignoreCulling; set => m_ignoreCulling = value; }
        public bool isOrthographic { get => m_isOrthographic; set { m_isOrthographic = value; MarkTextDirty(); } }
        public bool isOverlay { get => m_isOverlay; set { m_isOverlay = value; SetShaderDepth(); } }
        public bool isRightToLeftText { get => m_isRightToLeft; set { m_isRightToLeft = value; MarkTextDirty(); } }
        public bool isTextObjectScaleStatic
        {
            get => m_IsTextObjectScaleStatic;
            set
            {
                if (m_IsTextObjectScaleStatic != value)
                {
                    m_IsTextObjectScaleStatic = value;
                    CheckAndUpdateSdfLossyScale();
                }
            }
        }
        public bool isTextOverflowing => m_firstOverflowCharacterIndex != -1;
        public bool isTextTruncated => m_isTextTruncated;
        public bool isUsingBold => m_isUsingBold;
        public bool isUsingLegacyAnimationComponent { get => m_isUsingLegacyAnimationComponent; set => m_isUsingLegacyAnimationComponent = value; }
        public bool isVolumetricText { get => m_isVolumetricText; set { m_isVolumetricText = value; MarkTextDirty(); } }
        protected LayoutElement layoutElement => m_LayoutElement ?? (m_LayoutElement = GetComponent<LayoutElement>());
        public int layoutPriority => m_layoutPriority;
        public float lineSpacing { get => m_lineSpacing; set { if (m_lineSpacing != value) { m_lineSpacing = value; MarkTextDirty(); } } }
        public float lineSpacingAdjustment { get => m_lineSpacingMax; set { m_lineSpacingMax = value; MarkTextDirty(); } }
        public TMP_Text linkedTextComponent { get => m_linkedTextComponent; set { m_linkedTextComponent = value; MarkTextDirty(); } }
        public float mappingUvLineOffset { get => m_uvLineOffset; set { m_uvLineOffset = value; MarkTextDirty(); } }
        public virtual Vector4 margin { get => m_margin; set { if (m_margin != value) { m_margin = value; ComputeMarginSize(); MarkTextDirty(); } } }
        public float maxHeight => m_maxHeight;
        public int maxVisibleCharacters { get => m_maxVisibleCharacters; set { m_maxVisibleCharacters = value; MarkTextDirty(); } }
        public int maxVisibleLines { get => m_maxVisibleLines; set { m_maxVisibleLines = value; MarkTextDirty(); } }
        public int maxVisibleWords { get => m_maxVisibleWords; set { m_maxVisibleWords = value; MarkTextDirty(); } }
        public float maxWidth => m_maxWidth;
        public virtual Mesh mesh => EnsureMesh();
        public float minHeight => m_minHeight;
        public float minWidth => m_minWidth;
        public Color32 outlineColor { get => m_outlineColor; set { m_outlineColor = value; SetOutlineColor(value); } }
        public float outlineWidth { get => m_outlineWidth; set { m_outlineWidth = value; SetOutlineThickness(value); } }
        public TextOverflowModes overflowMode { get => m_overflowMode; set { if (m_overflowMode != value) { m_overflowMode = value; MarkTextDirty(); } } }
        public bool overrideColorTags { get => m_overrideHtmlColors; set { m_overrideHtmlColors = value; MarkTextDirty(); } }
        public int pageToDisplay { get => m_pageToDisplay; set { if (m_pageToDisplay != value) { m_pageToDisplay = value; MarkTextDirty(); } } }
        public float paragraphSpacing { get => m_paragraphSpacing; set { m_paragraphSpacing = value; MarkTextDirty(); } }
        public bool parseCtrlCharacters { get => m_parseCtrlCharacters; set { m_parseCtrlCharacters = value; MarkTextDirty(); } }
        public float pixelsPerUnit => 1f;
        public virtual float preferredHeight => GetPreferredHeight();
        public virtual float preferredWidth => GetPreferredWidth();
        public new RectTransform rectTransform => m_rectTransform ?? (m_rectTransform = GetComponent<RectTransform>());
        public TextRenderFlags renderMode { get => m_renderMode; set => m_renderMode = value; }
        public virtual float renderedHeight => GetRenderedHeight(false);
        public virtual float renderedWidth => GetRenderedWidth(false);
        public bool richText { get => m_isRichText; set { if (m_isRichText != value) { m_isRichText = value; MarkTextDirty(); } } }
        protected TMP_SpriteAnimator spriteAnimator => m_spriteAnimator ?? (m_spriteAnimator = GetComponent<TMP_SpriteAnimator>());
        public TMP_SpriteAsset spriteAsset { get => m_spriteAsset; set { m_spriteAsset = value; MarkTextDirty(); } }
        public TMP_StyleSheet styleSheet { get => m_StyleSheet; set { m_StyleSheet = value; MarkTextDirty(); } }

        public virtual string text
        {
            get
            {
                if (m_CharBufferAuthoritative)
                {
                    m_text = m_Engine.CharBufferLength > 0 ? new string(m_Engine.CharBuffer, 0, m_Engine.CharBufferLength) : string.Empty;
                    m_CharBufferAuthoritative = false;
                }
                return m_text;
            }
            set
            {
                string incoming = value ?? string.Empty;
                if (!m_CharBufferAuthoritative && m_text == incoming && m_BufferSyncedFromText)
                    return;
                m_text = incoming;
                m_Engine.SetFromString(m_text);
                m_BufferSyncedFromText = true;
                m_CharBufferAuthoritative = false;
                MarkTextDirty();
            }
        }

        public Bounds textBounds => GetTextBounds();
        public TMP_TextInfo textInfo
        {
            get
            {
                if (m_textInfo == null)
                    m_textInfo = new TMP_TextInfo(this);
                return m_textInfo;
            }
        }
        public ITextPreprocessor textPreprocessor { get => m_TextPreprocessor; set => m_TextPreprocessor = value; }
        public TMP_Style textStyle
        {
            get => m_StyleSheet != null ? m_StyleSheet.GetStyle(m_TextStyleHashCode) : TMP_Style.NormalStyle;
            set { m_TextStyleHashCode = value != null ? value.hashCode : 0; MarkTextDirty(); }
        }
        public TextWrappingModes textWrappingMode { get => m_TextWrappingMode; set { if (m_TextWrappingMode != value) { m_TextWrappingMode = value; MarkTextDirty(); } } }
        public bool tintAllSprites { get => m_tintAllSprites; set { m_tintAllSprites = value; MarkTextDirty(); } }
        public new Transform transform => m_transform ?? (m_transform = base.transform);
        public bool useMaxVisibleDescender { get => m_useMaxVisibleDescender; set { m_useMaxVisibleDescender = value; MarkTextDirty(); } }
        public bool vertexBufferAutoSizeReduction { get => m_VertexBufferAutoSizeReduction; set => m_VertexBufferAutoSizeReduction = value; }
        public VerticalAlignmentOptions verticalAlignment
        {
            get
            {
                ConvertLegacyAlignmentIfNeeded();
                return m_VerticalAlignment;
            }
            set
            {
                ConvertLegacyAlignmentIfNeeded();
                if (m_VerticalAlignment != value)
                {
                    m_VerticalAlignment = value;
                    m_textAlignment = TextAlignmentOptions.Converted;
                    MarkTextDirty();
                }
            }
        }
        public TextureMappingOptions verticalMapping { get => m_verticalMapping; set { m_verticalMapping = value; MarkTextDirty(); } }
        public float wordSpacing { get => m_wordSpacing; set { if (m_wordSpacing != value) { m_wordSpacing = value; MarkTextDirty(); } } }
        public float wordWrappingRatios { get => m_wordWrappingRatios; set { m_wordWrappingRatios = value; MarkTextDirty(); } }

        internal Mesh EnsureMesh()
        {
            if (m_mesh == null)
            {
                m_mesh = new Mesh();
                m_mesh.hideFlags = HideFlags.HideAndDontSave;
                m_mesh.name = "TMP_Mesh";
            }
            return m_mesh;
        }

        internal virtual float TextUnitScale => 1f;

        internal virtual float GetSdfLossyScale()
        {
            if (m_IsTextObjectScaleStatic)
                return 1f;
            Transform t = m_rectTransform != null ? (Transform)m_rectTransform : transform;
            if (t == null)
                return 1f;
            float sy = Mathf.Abs(t.lossyScale.y);
            return (sy > 1e-5f && !float.IsInfinity(sy)) ? sy : 1f;
        }

        internal bool CheckAndUpdateSdfLossyScale()
        {
            if (!m_HasBuiltSdfMesh || m_havePropertiesChanged)
                return false;

            float currentScale = GetSdfLossyScale();
            float tol = Mathf.Max(m_LastSdfLossyScale, 1e-5f) * 1e-4f;
            if (Mathf.Abs(currentScale - m_LastSdfLossyScale) <= tol)
                return false;

            return ApplySdfLossyScale(currentScale);
        }

        private bool ApplySdfLossyScale(float currentScale)
        {
            m_LastSdfLossyScale = currentScale;

            if (m_textInfo == null || m_textInfo.meshInfo == null || m_textInfo.characterInfo == null)
                return false;

            int charCount = Math.Min(m_textInfo.characterCount, m_textInfo.characterInfo.Length);
            int matCount = Math.Min(Math.Max(1, m_textInfo.materialCount), m_textInfo.meshInfo.Length);
            if (charCount <= 0 || matCount <= 0)
                return false;

            for (int c = 0; c < charCount; c++)
            {
                ref var ci = ref m_textInfo.characterInfo[c];
                if (!ci.isVisible || ci.elementType == TMP_TextElementType.Sprite) continue;
                int matIdx = ci.materialReferenceIndex;
                if (matIdx < 0 || matIdx >= matCount) continue;
                ref var mi = ref m_textInfo.meshInfo[matIdx];
                int vIdx = ci.vertexIndex;
                if (vIdx < 0 || vIdx + 3 >= mi.vertexCount) continue;
                if (mi.uvs0 == null || vIdx + 3 >= mi.uvs0.Length) continue;

                float charScale = ci.textElement != null ? ci.textElement.scale : 1f;
                float sdfScale = ci.scale * charScale * currentScale;
                bool isSynthBold = mi.uvs0[vIdx].w < 0f;
                float uvScale = isSynthBold ? -sdfScale : sdfScale;

                mi.uvs0[vIdx].w = uvScale;
                mi.uvs0[vIdx + 1].w = uvScale;
                mi.uvs0[vIdx + 2].w = uvScale;
                mi.uvs0[vIdx + 3].w = uvScale;

                if (mi.uvs2 != null && vIdx + 3 < mi.uvs2.Length)
                {
                    mi.uvs2[vIdx].y = uvScale;
                    mi.uvs2[vIdx + 1].y = uvScale;
                    mi.uvs2[vIdx + 2].y = uvScale;
                    mi.uvs2[vIdx + 3].y = uvScale;
                }
            }

            bool uploadedAny = false;
            for (int m = 0; m < matCount; m++)
            {
                ref var mi = ref m_textInfo.meshInfo[m];
                if (mi.vertexCount <= 0) continue;
                Mesh slotMesh = mi.mesh ?? (m == 0 ? m_mesh : GetSubMesh(m));
                if (slotMesh == null) continue;
                if (mi.uvs0 != null)
                    slotMesh.SetUVs(0, mi.uvs0);
                if (mi.uvs2 != null)
                    slotMesh.uv2 = mi.uvs2;
                UploadUpdatedMeshGeometry(slotMesh, m);
                uploadedAny = true;
            }

            return uploadedAny;
        }

        protected void MarkTextDirty()
        {
            m_havePropertiesChanged = true;
            m_isPreferredWidthDirty = true;
            m_isPreferredHeightDirty = true;
            SetVerticesDirty();
            SetLayoutDirty();
        }

        protected void EnsureBufferLoaded()
        {
            if (!m_BufferSyncedFromText && !m_CharBufferAuthoritative)
            {
                m_Engine.SetFromString(m_text);
                m_BufferSyncedFromText = true;
            }
        }

        internal static bool DoesMaterialMatchFontAtlas(Material mat, TMP_FontAsset fontAsset)
        {
            if (mat == null)
                return false;
            if (fontAsset == null)
                return true;
            Texture2D fontAtlas = fontAsset.GetAtlasTexture(0);
            if (fontAtlas == null)
                return true;
            if (!mat.HasProperty(ShaderUtilities.ID_MainTex))
                return false;
            Texture matTex = mat.GetTexture(ShaderUtilities.ID_MainTex);
            return matTex != null && (ReferenceEquals(matTex, fontAtlas) || matTex.GetInstanceID() == fontAtlas.GetInstanceID());
        }

        internal static Material ResolvePrimaryMaterial(TMP_FontAsset activeFont, Material candidate)
        {
            if (activeFont == null)
                return candidate;
            if (candidate != null && DoesMaterialMatchFontAtlas(candidate, activeFont))
                return candidate;
            if (activeFont.material != null)
                return activeFont.material;
            return candidate;
        }

        internal virtual Material GetCandidateSharedMaterial() => m_sharedMaterial;

        internal virtual void SyncResolvedSharedMaterial(Material resolved)
        {
            if (!ReferenceEquals(m_sharedMaterial, resolved))
            {
                m_sharedMaterial = resolved;
                m_Engine.InvalidateRatiosOffCache();
            }
            if (m_fontSharedMaterials != null && m_fontSharedMaterials.Length > 0 &&
                !ReferenceEquals(m_fontSharedMaterials[0], resolved))
            {
                m_fontSharedMaterials[0] = resolved;
            }
        }

        internal void GenerateTextMeshCore()
        {
            EnsureBufferLoaded();
            TMP_FontAsset activeFont = m_fontAsset != null ? m_fontAsset : TMP_Settings.defaultFontAsset;
            Material candidateMat = GetCandidateSharedMaterial();
            Material activeMat = ResolvePrimaryMaterial(activeFont, candidateMat);
            if (activeFont != null)
                SyncResolvedSharedMaterial(activeMat);
            Mesh targetMesh = EnsureMesh();

            Rect r = rectTransform != null ? rectTransform.rect : new Rect(-100f, -25f, 200f, 50f);
            float availW = Mathf.Max(0f, r.width - m_margin.x - m_margin.z);
            float availH = Mathf.Max(0f, r.height - m_margin.y - m_margin.w);

            Color32 col32 = m_fontColor;
            m_fontColor32 = col32;

            if (m_TextPreprocessor != null)
            {
                string src = m_CharBufferAuthoritative
                    ? (m_Engine.CharBufferLength > 0 ? new string(m_Engine.CharBuffer, 0, m_Engine.CharBufferLength) : string.Empty)
                    : (m_text ?? string.Empty);
                string pre = m_TextPreprocessor.PreprocessText(src);
                m_Engine.SetFromString(pre);
            }

            ConvertLegacyAlignmentIfNeeded();
            TextAlignmentOptions effectiveAlignment = (TextAlignmentOptions)((int)m_HorizontalAlignment | (int)m_VerticalAlignment);

            float baseSizeForParse = m_enableAutoSizing
                ? (m_fontSizeBase > 0f ? m_fontSizeBase : (m_fontSize > 0f ? m_fontSize : 36f))
                : (m_fontSize > 0f ? m_fontSize : 36f);
            m_Engine.ParseBuffer(
                m_Engine.CharBuffer,
                m_Engine.CharBufferLength,
                activeFont,
                col32,
                m_fontStyle,
                baseSizeForParse,
                m_isRichText,
                m_parseCtrlCharacters,
                m_overrideHtmlColors,
                m_StyleSheet ?? TMP_Settings.defaultStyleSheet,
                m_fontWeight,
                m_spriteAsset ?? TMP_Settings.defaultSpriteAsset,
                m_tintAllSprites || TMP_Settings.enableTintAllSprites);
            m_isUsingBold = m_Engine.HasBoldGlyphs;

            bool kerningEnabled = IsKerningEnabled();
            float unitScale = TextUnitScale;

            float resolvedFontSize = baseSizeForParse;
            if (m_enableAutoSizing)
            {
                resolvedFontSize = m_Engine.SolveAutoSize(
                    activeFont,
                    m_fontSizeMin,
                    m_fontSizeMax,
                    availW,
                    availH,
                    m_TextWrappingMode,
                    m_characterSpacing,
                    m_wordSpacing,
                    m_lineSpacing,
                    kerningEnabled,
                    unitScale);
                m_fontSize = resolvedFontSize;
            }
            else
            {
                resolvedFontSize = m_fontSize > 0f ? m_fontSize : 36f;
            }

            Vector2 layoutSize = m_Engine.LayoutLines(
                activeFont,
                resolvedFontSize,
                availW,
                availH,
                m_TextWrappingMode,
                m_overflowMode,
                m_characterSpacing,
                m_wordSpacing,
                m_lineSpacing,
                kerningEnabled,
                out int pageCount,
                out bool truncated,
                out int fittedChars,
                unitScale);

            m_isTextTruncated = truncated;
            m_firstOverflowCharacterIndex = truncated ? fittedChars : -1;
            m_RenderedWidth = layoutSize.x;
            m_RenderedHeight = layoutSize.y;
            m_isPreferredWidthDirty = true;
            m_isPreferredHeightDirty = true;

            float lossyScaleY = GetSdfLossyScale();

            m_Engine.PopulateTextInfoAndMesh(
                this,
                activeFont,
                activeMat,
                targetMesh,
                r,
                m_margin,
                resolvedFontSize,
                lossyScaleY,
                effectiveAlignment,
                m_overflowMode,
                m_pageToDisplay,
                m_characterSpacing,
                m_wordSpacing,
                m_lineSpacing,
                kerningEnabled,
                fittedChars,
                pageCount,
                textInfo,
                unitScale);

            m_LastSdfLossyScale = lossyScaleY;
            m_HasBuiltSdfMesh = true;
            if (isActiveAndEnabled && m_ActiveListIndex < 0)
                TMP_UpdateManager.RegisterActiveTextElement(this);

            m_characterCount = textInfo.characterCount;
            m_havePropertiesChanged = false;
            InvokeOnPreRenderText(textInfo);
            UploadMeshToRenderer(targetMesh, activeMat);
            UploadSubMeshesToRenderers(textInfo);
        }

        protected virtual void InvokeOnPreRenderText(TMP_TextInfo info) => OnPreRenderText?.Invoke(info);

        protected virtual void UploadMeshToRenderer(Mesh mesh, Material mat) { }
        internal virtual void UploadUpdatedMeshGeometry(Mesh mesh, int slotIndex) { }
        internal virtual void SyncSubMeshes(int materialCount, TMP_FontAsset[] fonts, TMP_SpriteAsset[] spriteAssets, Material[] materials, int[] atlasIndices) { }
        internal virtual Mesh GetSubMesh(int slotIndex) => null;
        internal virtual void UploadSubMeshesToRenderers(TMP_TextInfo info) { }

        public virtual void ForceMeshUpdate(bool ignoreActiveState = false, bool forceTextReparsing = false)
        {
            if (forceTextReparsing)
            {
                m_Engine.InvalidateRatiosOffCache();
                if (!m_CharBufferAuthoritative)
                    m_Engine.SetFromString(m_text);
                m_BufferSyncedFromText = true;
            }
            GenerateTextMeshCore();
        }

        public void SetCharArray(char[] sourceText)
        {
            SetCharArray(sourceText, 0, sourceText != null ? sourceText.Length : 0);
        }

        public void SetCharArray(char[] sourceText, int start, int length)
        {
            m_Engine.SetFromCharArray(sourceText, start, length);
            MarkCharBufferDirty();
        }

        public void SetText(char[] sourceText) => SetCharArray(sourceText);
        public void SetText(char[] sourceText, int start, int length) => SetCharArray(sourceText, start, length);
        public void SetText(string sourceText) => SetText(sourceText, true);
        public void SetText(string sourceText, bool syncTextInputBox = true)
        {
            m_text = sourceText ?? string.Empty;
            m_Engine.SetFromString(m_text);
            m_BufferSyncedFromText = true;
            m_CharBufferAuthoritative = false;
            MarkTextDirty();
        }

        public void SetText(StringBuilder sourceText)
        {
            if (sourceText == null) { m_Engine.CharBufferLength = 0; }
            else
            {
                m_Engine.EnsureCharCapacity(sourceText.Length);
                sourceText.CopyTo(0, m_Engine.CharBuffer, 0, sourceText.Length);
                m_Engine.CharBufferLength = sourceText.Length;
            }
            m_CharBufferAuthoritative = true;
            m_BufferSyncedFromText = true;
            MarkTextDirty();
        }

        public void SetText(string sourceText, float arg0) { m_Engine.SetFormatted(sourceText, 1, arg0); MarkCharBufferDirty(); }
        public void SetText(string sourceText, float arg0, float arg1) { m_Engine.SetFormatted(sourceText, 2, arg0, arg1); MarkCharBufferDirty(); }
        public void SetText(string sourceText, float arg0, float arg1, float arg2) { m_Engine.SetFormatted(sourceText, 3, arg0, arg1, arg2); MarkCharBufferDirty(); }
        public void SetText(string sourceText, float arg0, float arg1, float arg2, float arg3) { m_Engine.SetFormatted(sourceText, 4, arg0, arg1, arg2, arg3); MarkCharBufferDirty(); }
        public void SetText(string sourceText, float arg0, float arg1, float arg2, float arg3, float arg4) { m_Engine.SetFormatted(sourceText, 5, arg0, arg1, arg2, arg3, arg4); MarkCharBufferDirty(); }
        public void SetText(string sourceText, float arg0, float arg1, float arg2, float arg3, float arg4, float arg5) { m_Engine.SetFormatted(sourceText, 6, arg0, arg1, arg2, arg3, arg4, arg5); MarkCharBufferDirty(); }
        public void SetText(string sourceText, float arg0, float arg1, float arg2, float arg3, float arg4, float arg5, float arg6) { m_Engine.SetFormatted(sourceText, 7, arg0, arg1, arg2, arg3, arg4, arg5, arg6); MarkCharBufferDirty(); }
        public void SetText(string sourceText, float arg0, float arg1, float arg2, float arg3, float arg4, float arg5, float arg6, float arg7) { m_Engine.SetFormatted(sourceText, 8, arg0, arg1, arg2, arg3, arg4, arg5, arg6, arg7); MarkCharBufferDirty(); }

        private void MarkCharBufferDirty()
        {
            m_CharBufferAuthoritative = true;
            m_BufferSyncedFromText = true;
            m_havePropertiesChanged = true;
            m_isPreferredWidthDirty = true;
            m_isPreferredHeightDirty = true;
            SetVerticesDirty();
            SetLayoutDirty();
        }

        private readonly TMP_TextEngine m_MeasureEngine = new TMP_TextEngine();

        private const double k_PreferredValueRoundingScale = 100.0;
        private const double k_PreferredValueRoundingInvScale = 0.01;

        private static float RoundUpPreferredValue(float value)
        {
            if (float.IsNaN(value) || value <= 0f)
                return 0f;
            if (float.IsInfinity(value) || value >= 1e7f)
                return value;
            // Unity 6000.0.71f1 rounds non-empty preferred dimensions up to the next 0.01 step
            // (floor(value * 100 + 1) / 100), ensuring layout groups provide headroom against
            // float32 rect-minus-margin subtraction loss.
            return (float)(Math.Floor((double)value * k_PreferredValueRoundingScale + 1.0) * k_PreferredValueRoundingInvScale);
        }

        private Vector2 CalculatePreferredValues(char[] buffer, int length, float width, float height)
        {
            if (buffer == null || length <= 0)
                return Vector2.zero;

            TMP_FontAsset activeFont = m_fontAsset ?? TMP_Settings.defaultFontAsset;
            float fs = m_enableAutoSizing
                ? (m_fontSizeMax > 0f ? m_fontSizeMax : (m_fontSize > 0f ? m_fontSize : 36f))
                : (m_fontSize > 0f ? m_fontSize : 36f);
            bool kerningEnabled = IsKerningEnabled();
            m_MeasureEngine.ParseBuffer(
                buffer,
                length,
                activeFont,
                m_fontColor32,
                m_fontStyle,
                fs,
                m_isRichText,
                m_parseCtrlCharacters,
                m_overrideHtmlColors,
                m_StyleSheet ?? TMP_Settings.defaultStyleSheet,
                m_fontWeight,
                m_spriteAsset ?? TMP_Settings.defaultSpriteAsset,
                m_tintAllSprites || TMP_Settings.enableTintAllSprites);
            if (m_MeasureEngine.ParsedCount <= 0)
                return Vector2.zero;
            Vector2 sz = m_MeasureEngine.LayoutLines(activeFont, fs, width, height, m_TextWrappingMode, TextOverflowModes.Overflow, m_characterSpacing, m_wordSpacing, m_lineSpacing, kerningEnabled, out _, out _, out _, TextUnitScale);
            return new Vector2(
                RoundUpPreferredValue(sz.x + m_margin.x + m_margin.z),
                RoundUpPreferredValue(sz.y + m_margin.y + m_margin.w));
        }

        public Vector2 GetPreferredValues() => GetPreferredValues(float.PositiveInfinity, float.PositiveInfinity);

        public Vector2 GetPreferredValues(float width, float height)
        {
            EnsureBufferLoaded();
            return CalculatePreferredValues(m_Engine.CharBuffer, m_Engine.CharBufferLength, width, height);
        }

        public Vector2 GetPreferredValues(string text) => GetPreferredValues(text, float.PositiveInfinity, float.PositiveInfinity);

        public Vector2 GetPreferredValues(string text, float width, float height)
        {
            if (string.IsNullOrEmpty(text))
                return Vector2.zero;
            m_MeasureEngine.SetFromString(text);
            return CalculatePreferredValues(m_MeasureEngine.CharBuffer, m_MeasureEngine.CharBufferLength, width, height);
        }

        public virtual void UpdateVertexData() => UpdateVertexData(TMP_VertexDataUpdateFlags.All);

        public virtual void UpdateVertexData(TMP_VertexDataUpdateFlags flags)
        {
            if (m_textInfo == null || m_textInfo.meshInfo == null || m_textInfo.meshInfo.Length == 0)
                return;
            int count = Math.Min(Math.Max(1, m_textInfo.materialCount), m_textInfo.meshInfo.Length);
            for (int idx = 0; idx < count; idx++)
            {
                ref var mi = ref m_textInfo.meshInfo[idx];
                Mesh m = mi.mesh ?? (idx == 0 ? m_mesh : GetSubMesh(idx));
                if (m == null) continue;
                if ((flags & TMP_VertexDataUpdateFlags.Vertices) != 0 && mi.vertices != null)
                    m.vertices = mi.vertices;
                if ((flags & TMP_VertexDataUpdateFlags.Uv0) != 0 && mi.uvs0 != null)
                    m.SetUVs(0, mi.uvs0);
                if ((flags & TMP_VertexDataUpdateFlags.Uv2) != 0 && mi.uvs2 != null)
                    m.uv2 = mi.uvs2;
                if ((flags & TMP_VertexDataUpdateFlags.Colors32) != 0 && mi.colors32 != null)
                    m.colors32 = mi.colors32;
                if (idx == 0)
                    UploadMeshToRenderer(m, fontSharedMaterial);
            }
            if (count > 1)
                UploadSubMeshesToRenderers(m_textInfo);
        }

        public virtual void UpdateGeometry(Mesh mesh, int index)
        {
            if (index == 0)
                UploadMeshToRenderer(mesh, fontSharedMaterial);
            else if (m_textInfo != null)
                UploadSubMeshesToRenderers(m_textInfo);
        }

        public virtual void ClearMesh() => ClearMesh(true);
        public virtual void ClearMesh(bool uploadGeometry)
        {
            m_Engine.HasComputedBounds = false;
            m_Engine.ComputedTextBounds = default;
            if (m_textInfo != null) m_textInfo.ClearMeshInfo(uploadGeometry);
            if (uploadGeometry)
            {
                if (m_mesh != null)
                    UploadMeshToRenderer(m_mesh, fontSharedMaterial);
                if (m_textInfo != null)
                    UploadSubMeshesToRenderers(m_textInfo);
            }
        }

        public virtual string GetParsedText()
        {
            if (m_textInfo == null || m_textInfo.characterCount <= 0) return string.Empty;
            char[] arr = new char[m_textInfo.characterCount];
            for (int i = 0; i < arr.Length; i++) arr[i] = m_textInfo.characterInfo[i].character;
            return new string(arr);
        }

        public virtual TMP_TextInfo GetTextInfo(string text)
        {
            this.text = text;
            ForceMeshUpdate(true, true);
            return textInfo;
        }

        protected float GetPreferredWidth()
        {
            if (m_isPreferredWidthDirty)
            {
                m_preferredWidth = GetPreferredValues(float.PositiveInfinity, float.PositiveInfinity).x;
                m_isPreferredWidthDirty = false;
            }
            return m_preferredWidth;
        }

        protected float GetPreferredHeight()
        {
            if (m_isPreferredHeightDirty)
            {
                float w = (rectTransform != null && rectTransform.rect.width > 0f)
                    ? Mathf.Max(0f, rectTransform.rect.width - m_margin.x - m_margin.z)
                    : float.PositiveInfinity;
                m_preferredHeight = GetPreferredValues(w, float.PositiveInfinity).y;
                m_isPreferredHeightDirty = false;
            }
            return m_preferredHeight;
        }

        protected float GetRenderedWidth(bool onlyVisibleCharacters) => m_RenderedWidth;
        protected float GetRenderedHeight(bool onlyVisibleCharacters) => m_RenderedHeight;
        public Vector2 GetRenderedValues() => new Vector2(m_RenderedWidth, m_RenderedHeight);
        public Vector2 GetRenderedValues(bool onlyVisibleCharacters) => new Vector2(m_RenderedWidth, m_RenderedHeight);
        protected Bounds GetTextBounds() => m_Engine.HasComputedBounds ? m_Engine.ComputedTextBounds : (m_mesh != null ? m_mesh.bounds : new Bounds());
        protected Bounds GetTextBounds(bool onlyVisibleCharacters) => GetTextBounds();
        protected virtual Bounds GetCompoundBounds() => GetTextBounds();
        protected virtual Vector3[] GetTextContainerLocalCorners()
        {
            if (rectTransform != null) rectTransform.GetLocalCorners(m_textContainerLocalCorners);
            return m_textContainerLocalCorners;
        }

        public virtual void ComputeMarginSize()
        {
            if (rectTransform != null)
            {
                m_marginWidth = rectTransform.rect.width - m_margin.x - m_margin.z;
                m_marginHeight = rectTransform.rect.height - m_margin.y - m_margin.w;
            }
        }

        protected virtual Vector2 CalculatePreferredValues(ref float fontSize, Vector2 marginSize, bool isTextAutoSizingEnabled, TextWrappingModes textWrapMode)
        {
            return GetPreferredValues(marginSize.x, marginSize.y);
        }

        public override void CrossFadeAlpha(float alpha, float duration, bool ignoreTimeScale) => InternalCrossFadeAlpha(alpha, duration, ignoreTimeScale);
        public override void CrossFadeColor(Color targetColor, float duration, bool ignoreTimeScale, bool useAlpha) => InternalCrossFadeColor(targetColor, duration, ignoreTimeScale, useAlpha);
        protected virtual void InternalCrossFadeAlpha(float alpha, float duration, bool ignoreTimeScale) => base.CrossFadeAlpha(alpha, duration, ignoreTimeScale);
        protected virtual void InternalCrossFadeColor(Color targetColor, float duration, bool ignoreTimeScale, bool useAlpha) => base.CrossFadeColor(targetColor, duration, ignoreTimeScale, useAlpha);

        protected virtual Material CreateMaterialInstance(Material source) => source != null ? new Material(source) : null;
        protected virtual Material GetMaterial(Material mat) => ResolvePrimaryMaterial(m_fontAsset != null ? m_fontAsset : TMP_Settings.defaultFontAsset, mat);
        protected virtual Material[] GetMaterials(Material[] mats) => mats ?? Array.Empty<Material>();
        protected virtual Material[] GetSharedMaterials() => m_fontSharedMaterials ?? (m_sharedMaterial != null ? new[] { m_sharedMaterial } : Array.Empty<Material>());
        protected virtual void SetSharedMaterial(Material mat) { m_sharedMaterial = mat; m_Engine.InvalidateRatiosOffCache(); SetMaterialDirty(); }
        protected virtual void SetSharedMaterials(Material[] materials) { m_fontSharedMaterials = materials; if (materials != null && materials.Length > 0) m_sharedMaterial = materials[0]; m_Engine.InvalidateRatiosOffCache(); SetMaterialDirty(); }
        protected virtual float GetPaddingForMaterial() => ShaderUtilities.GetPadding(fontSharedMaterial, m_enableExtraPadding, m_isUsingBold);
        protected virtual float GetPaddingForMaterial(Material mat) => ShaderUtilities.GetPadding(mat, m_enableExtraPadding, m_isUsingBold);
        protected virtual void LoadFontAsset()
        {
            if (m_fontAsset == null)
                m_fontAsset = TMP_Settings.defaultFontAsset;
            if (m_fontAsset == null)
                return;
            Material resolved = ResolvePrimaryMaterial(m_fontAsset, GetCandidateSharedMaterial());
            SyncResolvedSharedMaterial(resolved);
        }
        protected void LoadDefaultSettings() { }
        protected void ParseInputText() => EnsureBufferLoaded();
        protected void AdjustLineOffset(int startIndex, int endIndex, float offset) { }
        protected float ConvertToFloat(char[] chars, int startIndex, int length) => ConvertToFloat(chars, startIndex, length, out _);
        protected float ConvertToFloat(char[] chars, int startIndex, int length, out int lastIndex)
        {
            lastIndex = startIndex + length;
            if (chars == null || length <= 0) return 0f;
            float.TryParse(new string(chars, startIndex, length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float r);
            return r;
        }
        protected virtual void DestroySubMeshObjects() { }
        protected void DoMissingGlyphCallback(int unicode, int stringIndex, TMP_FontAsset fontAsset) => OnMissingCharacter?.Invoke(unicode, stringIndex, text, fontAsset, this);
        protected virtual void DrawTextHighlight(Vector3 start, Vector3 end, ref int index, Color32 highlightColor) { }
        protected virtual void DrawUnderlineMesh(Vector3 start, Vector3 end, ref int index, float startScale, float endScale, float maxScale, float sdfScale, Color32 underlineColor) { }
        protected virtual void FillCharacterVertexBuffers(int i) { }
        protected virtual void FillCharacterVertexBuffers(int i, bool isVolumetric) { }
        protected virtual void FillSpriteVertexBuffers(int i) { }
        protected void GetEllipsisSpecialCharacter(TMP_FontAsset fontAsset) { }
        protected TMP_FontAsset GetFontAssetForWeight(int fontWeight) => m_fontAsset != null ? (m_fontAsset.GetTypefaceForWeight(m_fontStyle, (FontWeight)fontWeight) ?? m_fontAsset) : null;
        protected void GetSpecialCharacters(TMP_FontAsset fontAsset) { }
        protected void GetUnderlineSpecialCharacter(TMP_FontAsset fontAsset) { }
        protected Color32 HexCharsToColor(char[] hexChars, int tagCount) => HexCharsToColor(hexChars, 0, tagCount);
        protected Color32 HexCharsToColor(char[] hexChars, int startIndex, int length) => s_colorWhite;
        protected uint HexToInt(char hex) => (uint)TMP_TextUtilities.HexToInt(hex);
        protected float PackUV(float x, float y)
        {
            double x0 = Math.Floor(Mathf.Clamp01(x) * 511.0);
            double y0 = Math.Floor(Mathf.Clamp01(y) * 511.0);
            return (float)(x0 * 4096.0 + y0);
        }
        protected Vector2 PackUV(float x, float y, float scale) => new Vector2(PackUV(x, y), scale);
        protected void ReplaceTagWithCharacter(int[] chars, int insertionIndex, int tagLength, char c) { }
        protected void ResizeLineExtents(int size) { }
        protected virtual void SaveGlyphVertexInfo(float padding, float style_padding, Color32 vertexColor) { }
        protected virtual void SaveSpriteVertexInfo(Color32 vertexColor) { }
        protected virtual void SetActiveSubMeshes(bool state) { }
        protected virtual void SetCulling() { }
        protected virtual void SetFaceColor(Color32 color) { m_faceColor = color; }
        protected virtual void SetFontBaseMaterial(Material mat) { m_sharedMaterial = mat; }
        protected virtual void SetOutlineColor(Color32 color) { m_outlineColor = color; }
        protected virtual void SetOutlineThickness(float thickness) { m_outlineWidth = thickness; }
        protected virtual void SetShaderDepth() { }
        protected void SetTextSortingOrder(int[] order) { }
        protected void SetTextSortingOrder(VertexSortingOrder order) { m_geometrySortingOrder = order; }
        protected void SetVertexColorGradient(TMP_ColorGradient gradient) { m_fontColorGradientPreset = gradient; }
        public virtual void SetVertices(Vector3[] vertices) { if (m_mesh != null && vertices != null) m_mesh.vertices = vertices; }
        public virtual void UpdateMeshPadding() { m_Engine.InvalidateRatiosOffCache(); }

        protected override void OnDestroy()
        {
            TMP_UpdateManager.UnRegisterActiveTextElement(this);
            if (m_mesh != null)
            {
                if (Application.isPlaying) Destroy(m_mesh);
                else DestroyImmediate(m_mesh);
                m_mesh = null;
            }
            base.OnDestroy();
        }

        protected partial struct CharacterSubstitution
        {
            public int index;
            public uint unicode;
            public CharacterSubstitution(int index, uint unicode) { this.index = index; this.unicode = unicode; }
        }

        public delegate void MissingCharacterEventCallback(int unicode, int stringIndex, string text, TMP_FontAsset fontAsset, TMP_Text textComponent);

        protected partial struct SpecialCharacter
        {
            public TMP_Character character;
            public TMP_FontAsset fontAsset;
            public Material material;
            public int materialIndex;
            public SpecialCharacter(TMP_Character character, int materialIndex)
            {
                this.character = character;
                this.fontAsset = character != null ? character.textAsset as TMP_FontAsset : null;
                this.material = this.fontAsset != null ? this.fontAsset.material : null;
                this.materialIndex = materialIndex;
            }
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
