// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    internal partial class Renderer2DResources : global::UnityEngine.Rendering.IRenderPipelineResources
    {
        [global::UnityEngine.SerializeField]
        private int m_Version;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_LightShader;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_ProjectedShadowShader;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_SpriteShadowShader;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_SpriteUnshadowShader;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_GeometryShadowShader;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_GeometryUnshadowShader;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Texture2D m_FallOffLookup;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_CopyDepthPS;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Material m_DefaultLitMaterial;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Material m_DefaultUnlitMaterial;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Material m_DefaultMaskMaterial;
        public int version => 0;

        internal global::UnityEngine.Shader lightShader => m_LightShader;
        internal global::UnityEngine.Shader projectedShadowShader => m_ProjectedShadowShader;
        internal global::UnityEngine.Shader spriteShadowShader => m_SpriteShadowShader;
        internal global::UnityEngine.Shader spriteUnshadowShader => m_SpriteUnshadowShader;
        internal global::UnityEngine.Shader geometryShadowShader => m_GeometryShadowShader;
        internal global::UnityEngine.Shader geometryUnshadowShader => m_GeometryUnshadowShader;
        internal global::UnityEngine.Texture2D fallOffLookup => m_FallOffLookup;
        internal global::UnityEngine.Shader copyDepthPS => m_CopyDepthPS;
        internal global::UnityEngine.Material defaultLitMaterial => m_DefaultLitMaterial;
        internal global::UnityEngine.Material defaultUnlitMaterial => m_DefaultUnlitMaterial;
        internal global::UnityEngine.Material defaultMaskMaterial => m_DefaultMaskMaterial;
    }

}
