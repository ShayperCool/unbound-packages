// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEditor.Rendering.Universal.ShaderGUI
{
    public static partial class LitGUI
    {
        public static void DoClearCoat(global::UnityEditor.Rendering.Universal.ShaderGUI.LitGUI.LitProperties properties, global::UnityEditor.MaterialEditor materialEditor, global::UnityEngine.Material material) {  }
        public static void DoMetallicSpecularArea(global::UnityEditor.Rendering.Universal.ShaderGUI.LitGUI.LitProperties properties, global::UnityEditor.MaterialEditor materialEditor, global::UnityEngine.Material material) {  }
        public static void DoSmoothness(global::UnityEditor.MaterialEditor materialEditor, global::UnityEngine.Material material, global::UnityEditor.MaterialProperty smoothness, global::UnityEditor.MaterialProperty smoothnessMapChannel, string[] smoothnessChannelNames) {  }
        public static global::UnityEditor.Rendering.Universal.ShaderGUI.LitGUI.SmoothnessMapChannel GetSmoothnessMapChannel(global::UnityEngine.Material material) { return default; }
        public static void Inputs(global::UnityEditor.Rendering.Universal.ShaderGUI.LitGUI.LitProperties properties, global::UnityEditor.MaterialEditor materialEditor, global::UnityEngine.Material material) {  }
        public static void SetMaterialKeywords(global::UnityEngine.Material material) {  }

        public partial struct LitProperties
        {
            public global::UnityEditor.MaterialProperty bumpMapProp;
            public global::UnityEditor.MaterialProperty bumpScaleProp;
            public global::UnityEditor.MaterialProperty clearCoat;
            public global::UnityEditor.MaterialProperty clearCoatMap;
            public global::UnityEditor.MaterialProperty clearCoatMask;
            public global::UnityEditor.MaterialProperty clearCoatSmoothness;
            public global::UnityEditor.MaterialProperty highlights;
            public global::UnityEditor.MaterialProperty metallic;
            public global::UnityEditor.MaterialProperty metallicGlossMap;
            public global::UnityEditor.MaterialProperty occlusionMap;
            public global::UnityEditor.MaterialProperty occlusionStrength;
            public global::UnityEditor.MaterialProperty parallaxMapProp;
            public global::UnityEditor.MaterialProperty parallaxScaleProp;
            public global::UnityEditor.MaterialProperty reflections;
            public global::UnityEditor.MaterialProperty smoothness;
            public global::UnityEditor.MaterialProperty smoothnessMapChannel;
            public global::UnityEditor.MaterialProperty specColor;
            public global::UnityEditor.MaterialProperty specGlossMap;
            public global::UnityEditor.MaterialProperty workflowMode;
            public LitProperties(global::UnityEditor.MaterialProperty[] properties) { this = default;  }
        }

        public enum SmoothnessMapChannel
        {
            SpecularMetallicAlpha = 0,
            AlbedoAlpha = 1,
        }

        public static partial class Styles
        {
            public static global::UnityEngine.GUIContent clearCoatMaskText;
            public static global::UnityEngine.GUIContent clearCoatSmoothnessText;
            public static global::UnityEngine.GUIContent clearCoatText;
            public static global::UnityEngine.GUIContent heightMapText;
            public static global::UnityEngine.GUIContent highlightsText;
            public static global::UnityEngine.GUIContent metallicMapText;
            public static readonly string[] metallicSmoothnessChannelNames;
            public static global::UnityEngine.GUIContent occlusionText;
            public static global::UnityEngine.GUIContent reflectionsText;
            public static global::UnityEngine.GUIContent smoothnessMapChannelText;
            public static global::UnityEngine.GUIContent smoothnessText;
            public static global::UnityEngine.GUIContent specularMapText;
            public static readonly string[] specularSmoothnessChannelNames;
            public static global::UnityEngine.GUIContent workflowModeText;
        }

        public enum WorkflowMode
        {
            Specular = 0,
            Metallic = 1,
        }
    }

}
