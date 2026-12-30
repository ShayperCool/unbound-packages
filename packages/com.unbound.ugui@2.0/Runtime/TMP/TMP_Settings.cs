// Clean-room Unbound TMP_Settings (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.TextCore;

namespace TMPro
{
    [Serializable]
    public partial class TMP_Settings : ScriptableObject
    {
        public partial class LineBreakingTable
        {
            public HashSet<uint> leadingCharacters;
            public HashSet<uint> followingCharacters;
        }

        private static TMP_Settings s_Instance;
        private static bool s_HasAttemptedLoad;

        [SerializeField] internal string assetVersion = "2";
        [FormerlySerializedAs("m_enableWordWrapping")]
        [SerializeField] private TextWrappingModes m_TextWrappingMode = TextWrappingModes.Normal;
        [SerializeField] private bool m_enableKerning;
        [SerializeField] private List<OTL_FeatureTag> m_ActiveFontFeatures = new List<OTL_FeatureTag> { OTL_FeatureTag.kern };
        [SerializeField] private bool m_enableExtraPadding;
        [SerializeField] private bool m_enableTintAllSprites;
        [SerializeField] private bool m_enableParseEscapeCharacters = true;
        [SerializeField] private bool m_EnableRaycastTarget = true;
        [SerializeField] private bool m_GetFontFeaturesAtRuntime = true;
        [SerializeField] private int m_missingGlyphCharacter;
        [SerializeField] private bool m_ClearDynamicDataOnBuild = true;
        [SerializeField] private bool m_warningsDisabled = true;
        [SerializeField] private TMP_FontAsset m_defaultFontAsset;
        [SerializeField] private string m_defaultFontAssetPath = "Fonts & Materials/";
        [SerializeField] private float m_defaultFontSize = 36f;
        [SerializeField] private float m_defaultAutoSizeMinRatio = 0.5f;
        [SerializeField] private float m_defaultAutoSizeMaxRatio = 2f;
        [SerializeField] private Vector2 m_defaultTextMeshProTextContainerSize = new Vector2(20f, 5f);
        [SerializeField] private Vector2 m_defaultTextMeshProUITextContainerSize = new Vector2(200f, 50f);
        [SerializeField] private bool m_autoSizeTextContainer;
        [SerializeField] private bool m_IsTextObjectScaleStatic;
        [SerializeField] private List<TMP_FontAsset> m_fallbackFontAssets = new List<TMP_FontAsset>();
        [SerializeField] private bool m_matchMaterialPreset;
        [SerializeField] private bool m_HideSubTextObjects;
        [SerializeField] private TMP_SpriteAsset m_defaultSpriteAsset;
        [SerializeField] private string m_defaultSpriteAssetPath = "Sprite Assets/";
        [SerializeField] private bool m_enableEmojiSupport = true;
        [SerializeField] private uint m_MissingCharacterSpriteUnicode;
        [SerializeField] private List<TMP_Asset> m_EmojiFallbackTextAssets = new List<TMP_Asset>();
        [SerializeField] private string m_defaultColorGradientPresetsPath = "Color Gradient Presets/";
        [SerializeField] private TMP_StyleSheet m_defaultStyleSheet;
        [SerializeField] private string m_StyleSheetsResourcePath = "Style Sheets/";
        [SerializeField] private TextAsset m_leadingCharacters;
        [SerializeField] private TextAsset m_followingCharacters;
        [SerializeField] private bool m_UseModernHangulLineBreakingRules;

        private LineBreakingTable m_linebreakingRules;

        public static string version => "2.0.0";

        public static TMP_Settings instance
        {
            get
            {
                if (s_Instance == null && !s_HasAttemptedLoad)
                {
                    s_HasAttemptedLoad = true;
                    s_Instance = Resources.Load<TMP_Settings>("TMP Settings");
                }
                return s_Instance;
            }
        }

        public static TMP_Settings LoadDefaultSettings()
        {
            if (s_Instance == null)
            {
                s_HasAttemptedLoad = true;
                s_Instance = Resources.Load<TMP_Settings>("TMP Settings");
            }
            return s_Instance;
        }
        public static TMP_Settings GetSettings() => instance;
        public static TMP_FontAsset GetFontAsset() => instance != null ? instance.m_defaultFontAsset : null;
        public static TMP_SpriteAsset GetSpriteAsset() => instance != null ? instance.m_defaultSpriteAsset : null;
        public static TMP_StyleSheet GetStyleSheet() => instance != null ? instance.m_defaultStyleSheet : null;

        public static TextWrappingModes textWrappingMode => instance != null ? instance.m_TextWrappingMode : TextWrappingModes.Normal;
        public static bool enableKerning
        {
            get
            {
                if (instance == null) return false;
                var features = instance.m_ActiveFontFeatures;
                if (features != null)
                {
                    for (int i = 0; i < features.Count; i++)
                    {
                        if (features[i] == OTL_FeatureTag.kern)
                            return true;
                    }
                    return false;
                }
                return instance.m_enableKerning;
            }
        }
        public static List<OTL_FeatureTag> fontFeatures => instance != null ? instance.m_ActiveFontFeatures : null;
        public static bool enableExtraPadding => instance != null && instance.m_enableExtraPadding;
        public static bool enableTintAllSprites => instance != null && instance.m_enableTintAllSprites;
        public static bool enableParseEscapeCharacters => instance == null || instance.m_enableParseEscapeCharacters;
        public static bool enableRaycastTarget => instance == null || instance.m_EnableRaycastTarget;
        public static bool getFontFeaturesAtRuntime => instance == null || instance.m_GetFontFeaturesAtRuntime;
        public static int missingGlyphCharacter { get => instance != null ? instance.m_missingGlyphCharacter : 0; set { if (instance != null) instance.m_missingGlyphCharacter = value; } }
        public static bool clearDynamicDataOnBuild => instance == null || instance.m_ClearDynamicDataOnBuild;
        public static bool warningsDisabled => instance == null || instance.m_warningsDisabled;
        public static TMP_FontAsset defaultFontAsset { get => instance != null ? instance.m_defaultFontAsset : null; set { if (instance != null) instance.m_defaultFontAsset = value; } }
        public static string defaultFontAssetPath => instance != null ? instance.m_defaultFontAssetPath : "Fonts & Materials/";
        public static float defaultFontSize => instance != null ? instance.m_defaultFontSize : 36f;
        public static float defaultTextAutoSizingMinRatio => instance != null ? instance.m_defaultAutoSizeMinRatio : 0.5f;
        public static float defaultTextAutoSizingMaxRatio => instance != null ? instance.m_defaultAutoSizeMaxRatio : 2f;
        public static Vector2 defaultTextMeshProTextContainerSize => instance != null ? instance.m_defaultTextMeshProTextContainerSize : new Vector2(20f, 5f);
        public static Vector2 defaultTextMeshProUITextContainerSize => instance != null ? instance.m_defaultTextMeshProUITextContainerSize : new Vector2(200f, 50f);
        public static bool autoSizeTextContainer => instance != null && instance.m_autoSizeTextContainer;
        public static bool isTextObjectScaleStatic { get => instance != null && instance.m_IsTextObjectScaleStatic; set { if (instance != null) instance.m_IsTextObjectScaleStatic = value; } }
        public static List<TMP_FontAsset> fallbackFontAssets { get => instance != null ? instance.m_fallbackFontAssets : null; set { if (instance != null) instance.m_fallbackFontAssets = value; } }
        public static bool matchMaterialPreset => instance != null && instance.m_matchMaterialPreset;
        public static bool hideSubTextObjects => instance != null && instance.m_HideSubTextObjects;
        public static TMP_SpriteAsset defaultSpriteAsset { get => instance != null ? instance.m_defaultSpriteAsset : null; set { if (instance != null) instance.m_defaultSpriteAsset = value; } }
        public static string defaultSpriteAssetPath => instance != null ? instance.m_defaultSpriteAssetPath : "Sprite Assets/";
        public static bool enableEmojiSupport { get => instance == null || instance.m_enableEmojiSupport; set { if (instance != null) instance.m_enableEmojiSupport = value; } }
        public static uint missingCharacterSpriteUnicode { get => instance != null ? instance.m_MissingCharacterSpriteUnicode : 0u; set { if (instance != null) instance.m_MissingCharacterSpriteUnicode = value; } }
        public static List<TMP_Asset> emojiFallbackTextAssets { get => instance != null ? instance.m_EmojiFallbackTextAssets : null; set { if (instance != null) instance.m_EmojiFallbackTextAssets = value; } }
        public static string defaultColorGradientPresetsPath => instance != null ? instance.m_defaultColorGradientPresetsPath : "Color Gradient Presets/";
        public static TMP_StyleSheet defaultStyleSheet { get => instance != null ? instance.m_defaultStyleSheet : null; set { if (instance != null) instance.m_defaultStyleSheet = value; } }
        public static string styleSheetsResourcePath => instance != null ? instance.m_StyleSheetsResourcePath : "Style Sheets/";
        public static TextAsset leadingCharacters => instance != null ? instance.m_leadingCharacters : null;
        public static TextAsset followingCharacters => instance != null ? instance.m_followingCharacters : null;
        public static bool useModernHangulLineBreakingRules { get => instance != null && instance.m_UseModernHangulLineBreakingRules; set { if (instance != null) instance.m_UseModernHangulLineBreakingRules = value; } }

        public static LineBreakingTable linebreakingRules
        {
            get
            {
                if (instance == null) return null;
                if (instance.m_linebreakingRules == null)
                    LoadLinebreakingRules();
                return instance.m_linebreakingRules;
            }
        }

        public static void LoadLinebreakingRules()
        {
            if (instance == null) return;
            if (instance.m_linebreakingRules == null)
                instance.m_linebreakingRules = new LineBreakingTable();
            instance.m_linebreakingRules.leadingCharacters = BuildCharTable(instance.m_leadingCharacters);
            instance.m_linebreakingRules.followingCharacters = BuildCharTable(instance.m_followingCharacters);
        }

        private static HashSet<uint> BuildCharTable(TextAsset asset)
        {
            var set = new HashSet<uint>();
            if (asset == null || string.IsNullOrEmpty(asset.text)) return set;
            string txt = asset.text;
            for (int i = 0; i < txt.Length; i++)
                set.Add(txt[i]);
            return set;
        }

        public static void DelayShowPackageImporterWindow() { }

        internal static void ResetStaticsForDomainReload()
        {
            s_Instance = null;
            s_HasAttemptedLoad = false;
        }
    }
}
