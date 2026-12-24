// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEditor.Rendering.Universal.ShaderGUI
{
    public static partial class SimpleLitGUI
    {
        public static void Advanced(global::UnityEditor.Rendering.Universal.ShaderGUI.SimpleLitGUI.SimpleLitProperties properties) {  }
        public static void DoSpecularArea(global::UnityEditor.Rendering.Universal.ShaderGUI.SimpleLitGUI.SimpleLitProperties properties, global::UnityEditor.MaterialEditor materialEditor, global::UnityEngine.Material material) {  }
        public static void Inputs(global::UnityEditor.Rendering.Universal.ShaderGUI.SimpleLitGUI.SimpleLitProperties properties, global::UnityEditor.MaterialEditor materialEditor, global::UnityEngine.Material material) {  }
        public static void SetMaterialKeywords(global::UnityEngine.Material material) {  }

        public partial struct SimpleLitProperties
        {
            public global::UnityEditor.MaterialProperty bumpMapProp;
            public global::UnityEditor.MaterialProperty smoothness;
            public global::UnityEditor.MaterialProperty smoothnessMapChannel;
            public global::UnityEditor.MaterialProperty specColor;
            public global::UnityEditor.MaterialProperty specGlossMap;
            public global::UnityEditor.MaterialProperty specHighlights;
            public SimpleLitProperties(global::UnityEditor.MaterialProperty[] properties) { this = default;  }
        }

        public enum SmoothnessMapChannel
        {
            SpecularAlpha = 0,
            AlbedoAlpha = 1,
        }

        public enum SpecularSource
        {
            SpecularTextureAndColor = 0,
            NoSpecular = 1,
        }

        public static partial class Styles
        {
            public static global::UnityEngine.GUIContent specularMapText;
        }
    }

}
