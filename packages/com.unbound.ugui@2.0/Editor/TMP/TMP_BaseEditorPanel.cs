// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro.EditorUtilities
{
    public abstract partial class TMP_BaseEditorPanel : global::UnityEditor.Editor
    {
        protected static readonly global::UnityEngine.GUIContent k_ExtraSettingsLabel;
        protected static string[] k_UiStateLabel;
        protected global::UnityEditor.SerializedProperty m_AutoSizingProp;
        protected global::UnityEditor.SerializedProperty m_CharWidthMaxAdjProp;
        protected global::UnityEditor.SerializedProperty m_CharacterSpacingProp;
        protected global::UnityEditor.SerializedProperty m_CheckPaddingRequiredProp;
        protected global::UnityEditor.SerializedProperty m_ColorModeProp;
        protected global::UnityEditor.SerializedProperty m_EmojiFallbackSupportProp;
        protected global::UnityEditor.SerializedProperty m_EnableEscapeCharacterParsingProp;
        protected global::UnityEditor.SerializedProperty m_EnableExtraPaddingProp;
        protected global::UnityEditor.SerializedProperty m_EnableVertexGradientProp;
        protected global::UnityEditor.SerializedProperty m_FontAssetProp;
        protected global::UnityEditor.SerializedProperty m_FontColorGradientPresetProp;
        protected global::UnityEditor.SerializedProperty m_FontColorGradientProp;
        protected global::UnityEditor.SerializedProperty m_FontColorProp;
        protected global::UnityEditor.SerializedProperty m_FontFeaturesActiveProp;
        protected global::UnityEditor.SerializedProperty m_FontSharedMaterialProp;
        protected global::UnityEditor.SerializedProperty m_FontSizeBaseProp;
        protected global::UnityEditor.SerializedProperty m_FontSizeMaxProp;
        protected global::UnityEditor.SerializedProperty m_FontSizeMinProp;
        protected global::UnityEditor.SerializedProperty m_FontSizeProp;
        protected global::UnityEditor.SerializedProperty m_FontStyleProp;
        protected global::UnityEditor.SerializedProperty m_GeometrySortingOrderProp;
        protected global::UnityEngine.Vector3[] m_HandlePoints;
        protected global::UnityEditor.SerializedProperty m_HasFontAssetChangedProp;
        protected bool m_HavePropertiesChanged;
        protected global::UnityEditor.SerializedProperty m_HorizontalAlignmentProp;
        protected global::UnityEditor.SerializedProperty m_HorizontalMappingProp;
        protected bool m_IsPresetListDirty;
        protected global::UnityEditor.SerializedProperty m_IsRichTextProp;
        protected global::UnityEditor.SerializedProperty m_IsRightToLeftProp;
        protected global::UnityEditor.SerializedProperty m_IsTextObjectScaleStaticProp;
        protected global::UnityEditor.SerializedProperty m_LineSpacingMaxProp;
        protected global::UnityEditor.SerializedProperty m_LineSpacingProp;
        protected global::UnityEditor.SerializedProperty m_LinkedTextComponentProp;
        protected global::UnityEditor.SerializedProperty m_MarginProp;
        protected global::System.Collections.Generic.Dictionary<int, int> m_MaterialPresetIndexLookup;
        protected global::UnityEngine.GUIContent[] m_MaterialPresetNames;
        protected int m_MaterialPresetSelectionIndex;
        protected global::UnityEngine.Material[] m_MaterialPresets;
        protected global::UnityEditor.SerializedProperty m_OverrideHtmlColorProp;
        protected global::UnityEditor.SerializedProperty m_PageToDisplayProp;
        protected global::UnityEditor.SerializedProperty m_ParagraphSpacingProp;
        protected global::UnityEditor.SerializedProperty m_ParentLinkedTextComponentProp;
        protected global::TMPro.TMP_Text m_PreviousLinkedTextComponent;
        protected global::UnityEngine.Vector3[] m_RectCorners;
        protected global::UnityEngine.RectTransform m_RectTransform;
        protected string m_RtlText;
        protected global::UnityEditor.SerializedProperty m_SpriteAssetProp;
        protected global::UnityEngine.GUIContent[] m_StyleNames;
        protected int m_StyleSelectionIndex;
        protected global::UnityEditor.SerializedProperty m_StyleSheetAssetProp;
        protected global::System.Collections.Generic.List<global::TMPro.TMP_Style> m_Styles;
        protected global::UnityEngine.Material m_TargetMaterial;
        protected global::UnityEditor.SerializedProperty m_TextAlignmentProp;
        protected global::TMPro.TMP_Text m_TextComponent;
        protected global::UnityEditor.SerializedProperty m_TextOverflowModeProp;
        protected global::UnityEditor.SerializedProperty m_TextProp;
        protected global::UnityEditor.SerializedProperty m_TextStyleHashCodeProp;
        protected global::System.Collections.Generic.Dictionary<int, int> m_TextStyleIndexLookup;
        protected global::UnityEditor.SerializedProperty m_TextWrappingModeProp;
        protected global::UnityEditor.SerializedProperty m_UseMaxVisibleDescenderProp;
        protected global::UnityEditor.SerializedProperty m_UvLineOffsetProp;
        protected global::UnityEditor.SerializedProperty m_VerticalAlignmentProp;
        protected global::UnityEditor.SerializedProperty m_VerticalMappingProp;
        protected global::UnityEditor.SerializedProperty m_WordSpacingProp;
        protected global::UnityEditor.SerializedProperty m_WordWrappingRatiosProp;
        protected static int s_EventId;
        public int selAlignGridA;
        public int selAlignGridB;
        protected void DrawEmojiFallbackSupport() {  }
        protected abstract void DrawExtraSettings();
        protected void DrawFontFeatures() {  }
        protected void DrawGeometrySorting() {  }
        protected void DrawIsTextObjectScaleStatic() {  }
        protected void DrawMainSettings() {  }
        protected void DrawMarginProperty(global::UnityEditor.SerializedProperty property, global::UnityEngine.GUIContent label) {  }
        protected void DrawMargins() {  }
        protected void DrawPadding() {  }
        protected void DrawParsing() {  }
        protected void DrawPropertySlider(global::UnityEngine.GUIContent label, global::UnityEditor.SerializedProperty property) {  }
        protected void DrawRichText() {  }
        protected void DrawSpriteAsset() {  }
        protected void DrawStyleSheet() {  }
        protected void DrawTextInput() {  }
        protected void DrawTextureMapping() {  }
        protected global::UnityEngine.GUIContent[] GetMaterialPresets() { return default(global::UnityEngine.GUIContent[]); }
        protected global::UnityEngine.GUIContent[] GetStyleNames() { return default(global::UnityEngine.GUIContent[]); }
        protected abstract bool IsMixSelectionTypes();
        protected virtual void OnDisable() {  }
        protected virtual void OnEnable() {  }
        public override void OnInspectorGUI() { DrawDefaultInspector(); }
        public void OnSceneGUI() {  }
        protected abstract void OnUndoRedo();
        protected partial struct Foldout
        {
            public static bool extraSettings;
            public static bool materialInspector;
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
