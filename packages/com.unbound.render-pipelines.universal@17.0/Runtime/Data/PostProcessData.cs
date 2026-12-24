// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    public partial class PostProcessData : global::UnityEngine.ScriptableObject
    {
        public global::UnityEngine.Rendering.Universal.PostProcessData.ShaderResources shaders;
        public global::UnityEngine.Rendering.Universal.PostProcessData.TextureResources textures;
        public PostProcessData() {  }

        [global::System.Serializable]
        internal partial class CreatePostProcessDataAsset
        {
        }

        [global::System.Serializable]
        [global::UnityEngine.Rendering.SupportedOnRenderPipeline(typeof(global::UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset))]
        public sealed partial class ShaderResources : global::UnityEngine.Rendering.IRenderPipelineResources
        {
            public global::UnityEngine.Shader LensFlareDataDrivenPS;
            public global::UnityEngine.Shader LensFlareScreenSpacePS;
            public global::UnityEngine.Shader bloomPS;
            public global::UnityEngine.Shader bokehDepthOfFieldPS;
            public global::UnityEngine.Shader cameraMotionBlurPS;
            public global::UnityEngine.Shader easuPS;
            public global::UnityEngine.Shader finalPostPassPS;
            public global::UnityEngine.Shader gaussianDepthOfFieldPS;
            public global::UnityEngine.Shader lutBuilderHdrPS;
            public global::UnityEngine.Shader lutBuilderLdrPS;
            public global::UnityEngine.Shader paniniProjectionPS;
            public global::UnityEngine.Shader scalingSetupPS;
            public global::UnityEngine.Shader stopNanPS;
            public global::UnityEngine.Shader subpixelMorphologicalAntialiasingPS;
            public global::UnityEngine.Shader temporalAntialiasingPS;
            public global::UnityEngine.Shader uberPostPS;
            [global::UnityEngine.SerializeField]
            private int m_ShaderResourcesVersion;
            public bool isAvailableInPlayerBuild { get => default; }
            public int version { get => default; }
            public ShaderResources() {  }
        }

        [global::System.Serializable]
        [global::UnityEngine.Rendering.SupportedOnRenderPipeline(typeof(global::UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset))]
        public sealed partial class TextureResources : global::UnityEngine.Rendering.IRenderPipelineResources
        {
            public global::UnityEngine.Texture2D[] blueNoise16LTex;
            public global::UnityEngine.Texture2D[] filmGrainTex;
            public global::UnityEngine.Texture2D smaaAreaTex;
            public global::UnityEngine.Texture2D smaaSearchTex;
            [global::UnityEngine.SerializeField]
            private int m_TexturesResourcesVersion;
            public bool isAvailableInPlayerBuild { get => default; }
            public int version { get => default; }
            public TextureResources() {  }
        }
    }

}
