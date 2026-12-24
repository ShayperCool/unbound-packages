// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEditor.Rendering.Universal.ShaderGUI
{
    public static partial class ParticleGUI
    {
        public static void DoVertexStreamsArea(global::UnityEngine.Material material, global::System.Collections.Generic.List<global::UnityEngine.ParticleSystemRenderer> renderers, bool useLighting = false) {  }
        public static void FadingOptions(global::UnityEngine.Material material, global::UnityEditor.MaterialEditor materialEditor, global::UnityEditor.Rendering.Universal.ShaderGUI.ParticleGUI.ParticleProperties properties) {  }
        public static void SetMaterialKeywords(global::UnityEngine.Material material) {  }
        public static void SetupMaterialWithColorMode(global::UnityEngine.Material material) {  }

        public enum ColorMode
        {
            Multiply = 0,
            Additive = 1,
            Subtractive = 2,
            Overlay = 3,
            Color = 4,
            Difference = 5,
        }

        public partial struct ParticleProperties
        {
            public global::UnityEditor.MaterialProperty cameraFadingEnabled;
            public global::UnityEditor.MaterialProperty cameraFarFadeDistance;
            public global::UnityEditor.MaterialProperty cameraNearFadeDistance;
            public global::UnityEditor.MaterialProperty colorMode;
            public global::UnityEditor.MaterialProperty distortionBlend;
            public global::UnityEditor.MaterialProperty distortionEnabled;
            public global::UnityEditor.MaterialProperty distortionStrength;
            public global::UnityEditor.MaterialProperty flipbookMode;
            public global::UnityEditor.MaterialProperty softParticlesEnabled;
            public global::UnityEditor.MaterialProperty softParticlesFarFadeDistance;
            public global::UnityEditor.MaterialProperty softParticlesNearFadeDistance;
            public ParticleProperties(global::UnityEditor.MaterialProperty[] properties) { this = default;  }
        }

        public static partial class Styles
        {
            public static global::UnityEngine.GUIContent VertexStreams;
            public static global::UnityEngine.GUIContent cameraFadingDistanceText;
            public static global::UnityEngine.GUIContent cameraFadingEnabled;
            public static global::UnityEngine.GUIContent cameraFarFadeDistanceText;
            public static global::UnityEngine.GUIContent cameraNearFadeDistanceText;
            public static global::UnityEngine.GUIContent colorMode;
            public static global::UnityEngine.GUIContent distortionBlend;
            public static global::UnityEngine.GUIContent distortionEnabled;
            public static global::UnityEngine.GUIContent distortionStrength;
            public static global::UnityEngine.GUIContent flipbookMode;
            public static global::UnityEngine.GUIContent softParticlesEnabled;
            public static global::UnityEngine.GUIContent softParticlesFadeText;
            public static global::UnityEngine.GUIContent softParticlesFarFadeDistanceText;
            public static global::UnityEngine.GUIContent softParticlesNearFadeDistanceText;
            public static string streamAnimBlendText;
            public static string streamAnimFrameText;
            public static global::UnityEngine.GUIContent streamApplyToAllSystemsText;
            public static string streamColorInstancedText;
            public static string streamColorText;
            public static string streamNormalText;
            public static string streamPositionText;
            public static string streamTangentText;
            public static string streamUV2Text;
            public static string streamUVText;
            public static string undoApplyCustomVertexStreams;
            public static global::UnityEngine.GUIStyle vertexStreamIcon;
        }
    }

}
