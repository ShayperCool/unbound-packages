// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEditor
{
    public abstract partial class BaseShaderGUI : global::UnityEditor.ShaderGUI
    {
        public bool m_FirstTimeApply;
        protected global::UnityEditor.MaterialProperty addPrecomputedVelocityProp { get; set; }
        protected global::UnityEditor.MaterialProperty alphaClipProp { get; set; }
        protected global::UnityEditor.MaterialProperty alphaCutoffProp { get; set; }
        protected global::UnityEditor.MaterialProperty baseColorProp { get; set; }
        protected global::UnityEditor.MaterialProperty baseMapProp { get; set; }
        protected global::UnityEditor.MaterialProperty blendModeProp { get; set; }
        protected global::UnityEditor.MaterialProperty castShadowsProp { get; set; }
        protected global::UnityEditor.MaterialProperty cullingProp { get; set; }
        protected global::UnityEditor.MaterialProperty emissionColorProp { get; set; }
        protected global::UnityEditor.MaterialProperty emissionMapProp { get; set; }
        protected global::UnityEditor.MaterialEditor materialEditor { get; set; }
        protected virtual uint materialFilter { get => default; }
        protected global::UnityEditor.MaterialProperty preserveSpecProp { get; set; }
        protected global::UnityEditor.MaterialProperty queueControlProp { get; set; }
        protected global::UnityEditor.MaterialProperty queueOffsetProp { get; set; }
        protected global::UnityEditor.MaterialProperty receiveShadowsProp { get; set; }
        protected global::UnityEditor.MaterialProperty surfaceTypeProp { get; set; }
        protected global::UnityEditor.MaterialProperty ztestProp { get; set; }
        protected global::UnityEditor.MaterialProperty zwriteProp { get; set; }
        public override void AssignNewShaderToMaterial(global::UnityEngine.Material material, global::UnityEngine.Shader oldShader, global::UnityEngine.Shader newShader) {  }
        public void DoPopup(global::UnityEngine.GUIContent label, global::UnityEditor.MaterialProperty property, string[] options) {  }
        public virtual void DrawAdvancedOptions(global::UnityEngine.Material material) {  }
        public virtual void DrawBaseProperties(global::UnityEngine.Material material) {  }
        protected virtual void DrawEmissionProperties(global::UnityEngine.Material material, bool keyword) {  }
        public static void DrawNormalArea(global::UnityEditor.MaterialEditor materialEditor, global::UnityEditor.MaterialProperty bumpMap, global::UnityEditor.MaterialProperty bumpMapScale = null) {  }
        protected void DrawQueueOffsetField() {  }
        public virtual void DrawSurfaceInputs(global::UnityEngine.Material material) {  }
        public virtual void DrawSurfaceOptions(global::UnityEngine.Material material) {  }
        protected static void DrawTileOffset(global::UnityEditor.MaterialEditor materialEditor, global::UnityEditor.MaterialProperty textureProp) {  }
        public virtual void FillAdditionalFoldouts(global::UnityEditor.Rendering.MaterialHeaderScopeList materialScopesList) {  }
        public virtual void FindProperties(global::UnityEditor.MaterialProperty[] properties) {  }
        public static global::UnityEditor.MaterialProperty FindProperty(string propertyName, global::UnityEditor.MaterialProperty[] properties) { return default; }
        public static global::UnityEditor.MaterialProperty FindProperty(string propertyName, global::UnityEditor.MaterialProperty[] properties, bool propertyIsMandatory) { return default; }
        public virtual void MaterialChanged(global::UnityEngine.Material material) {  }
        public override void OnGUI(global::UnityEditor.MaterialEditor materialEditorIn, global::UnityEditor.MaterialProperty[] properties) {  }
        public virtual void OnOpenGUI(global::UnityEngine.Material material, global::UnityEditor.MaterialEditor materialEditor) {  }
        public static void SetMaterialKeywords(global::UnityEngine.Material material, global::System.Action<global::UnityEngine.Material> shadingModelFunc = null, global::System.Action<global::UnityEngine.Material> shaderFunc = null) {  }
        public static void SetupMaterialBlendMode(global::UnityEngine.Material material) {  }
        public void ShaderPropertiesGUI(global::UnityEngine.Material material) {  }
        public static global::UnityEngine.Rect TextureColorProps(global::UnityEditor.MaterialEditor materialEditor, global::UnityEngine.GUIContent label, global::UnityEditor.MaterialProperty textureProp, global::UnityEditor.MaterialProperty colorProp, bool hdr = false) { return default; }
        public static void TwoFloatSingleLine(global::UnityEngine.GUIContent title, global::UnityEditor.MaterialProperty prop1, global::UnityEngine.GUIContent prop1Label, global::UnityEditor.MaterialProperty prop2, global::UnityEngine.GUIContent prop2Label, global::UnityEditor.MaterialEditor materialEditor, float labelWidth = 30f) {  }

        public enum BlendMode
        {
            Alpha = 0,
            Premultiply = 1,
            Additive = 2,
            Multiply = 3,
        }

        [global::System.Flags]
        protected enum Expandable
        {
            SurfaceOptions = 1,
            SurfaceInputs = 2,
            Advanced = 4,
            Details = 8,
        }

        public enum QueueControl
        {
            Auto = 0,
            UserOverride = 1,
        }

        public enum RenderFace
        {
            Front = 2,
            Back = 1,
            Both = 0,
        }

        public enum SmoothnessSource
        {
            SpecularAlpha = 0,
            BaseAlpha = 1,
        }

        protected partial class Styles
        {
            public static readonly global::UnityEngine.GUIContent AdvancedLabel;
            public static readonly global::UnityEngine.GUIContent SurfaceInputs;
            public static readonly global::UnityEngine.GUIContent SurfaceOptions;
            public static readonly global::UnityEngine.GUIContent alphaClipText;
            public static readonly global::UnityEngine.GUIContent alphaClipThresholdText;
            public static readonly global::UnityEngine.GUIContent baseMap;
            public static readonly string[] blendModeNames;
            public static readonly global::UnityEngine.GUIContent blendingMode;
            public static readonly global::UnityEngine.GUIContent bumpScaleNotSupported;
            public static readonly global::UnityEngine.GUIContent castShadowText;
            public static readonly global::UnityEngine.GUIContent cullingText;
            public static readonly global::UnityEngine.GUIContent documentationIcon;
            public static readonly global::UnityEngine.GUIContent emissionMap;
            public static readonly global::UnityEngine.GUIContent fixNormalNow;
            public static readonly global::UnityEngine.GUIContent normalMapText;
            public static readonly global::UnityEngine.GUIContent preserveSpecularText;
            public static readonly global::UnityEngine.GUIContent queueControl;
            public static readonly string[] queueControlNames;
            public static readonly global::UnityEngine.GUIContent queueSlider;
            public static readonly global::UnityEngine.GUIContent receiveShadowText;
            public static readonly string[] renderFaceNames;
            public static readonly global::UnityEngine.GUIContent surfaceType;
            public static readonly string[] surfaceTypeNames;
            public static readonly string[] ztestNames;
            public static readonly global::UnityEngine.GUIContent ztestText;
            public static readonly int[] ztestValues;
            public static readonly string[] zwriteNames;
            public static readonly global::UnityEngine.GUIContent zwriteText;
            public Styles() {  }
        }

        public enum SurfaceType
        {
            Opaque = 0,
            Transparent = 1,
        }
    }

}
