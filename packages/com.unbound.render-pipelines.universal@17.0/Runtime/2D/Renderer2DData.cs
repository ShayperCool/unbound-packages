using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEngine.Rendering.Universal
{
    [Serializable]
    public partial class Renderer2DData : ScriptableRendererData
    {
        [SerializeField] private LayerMask m_LayerMask = -1;
        [SerializeField] private TransparencySortMode m_TransparencySortMode = TransparencySortMode.Default;
        [SerializeField] private Vector3 m_TransparencySortAxis = Vector3.forward;
        [SerializeField] private float m_HDREmulationScale = 1.0f;
        [SerializeField] private float m_LightRenderTextureScale = 0.5f;
        [SerializeField, FormerlySerializedAs("m_LightOperations")] private Light2DBlendStyle[] m_LightBlendStyles = CreateDefaultBlendStyles();
        [SerializeField] private bool m_UseDepthStencilBuffer = true;
        [SerializeField] private bool m_UseCameraSortingLayersTexture = false;
        [SerializeField] private int m_CameraSortingLayersTextureBound = 0;
        [SerializeField] private Downsampling m_CameraSortingLayerDownsamplingMethod = Downsampling.None;
        [SerializeField] private uint m_MaxLightRenderTextureCount = 16;
        [SerializeField] private uint m_MaxShadowRenderTextureCount = 1;
        [SerializeField] private PostProcessData m_PostProcessData = null;
        [SerializeField] private Renderer2DDefaultMaterialType m_DefaultMaterialType = Renderer2DDefaultMaterialType.Lit;
        [SerializeField] private Material m_DefaultCustomMaterial = null;

        public float hdrEmulationScale => m_HDREmulationScale;
        public Light2DBlendStyle[] lightBlendStyles => m_LightBlendStyles;
        internal float lightRenderTextureScale => m_LightRenderTextureScale > 0.01f ? m_LightRenderTextureScale : 0.5f;
        internal LayerMask layerMask => m_LayerMask;
        internal PostProcessData postProcessData => m_PostProcessData;
        internal bool useCameraSortingLayerTexture => m_UseCameraSortingLayersTexture;
        internal int cameraSortingLayerBoundsIndex => m_CameraSortingLayersTextureBound;
        internal Downsampling cameraSortingLayerDownsamplingMethod => m_CameraSortingLayerDownsamplingMethod;
        internal TransparencySortMode transparencySortMode { get => m_TransparencySortMode; set => m_TransparencySortMode = value; }
        internal Vector3 transparencySortAxis { get => m_TransparencySortAxis; set => m_TransparencySortAxis = value; }

        private static Light2DBlendStyle[] CreateDefaultBlendStyles()
        {
            return new Light2DBlendStyle[]
            {
                new Light2DBlendStyle { name = "Multiply", blendMode = Light2DBlendStyle.BlendMode.Multiply },
                new Light2DBlendStyle { name = "Additive", blendMode = Light2DBlendStyle.BlendMode.Additive },
                new Light2DBlendStyle { name = "Multiply with Mask", blendMode = Light2DBlendStyle.BlendMode.Multiply, maskTextureChannel = Light2DBlendStyle.TextureChannel.R },
                new Light2DBlendStyle { name = "Additive with Mask", blendMode = Light2DBlendStyle.BlendMode.Additive, maskTextureChannel = Light2DBlendStyle.TextureChannel.G },
            };
        }

        public Renderer2DData() { }

        protected override ScriptableRenderer Create()
        {
            return new Renderer2D(this);
        }

        [NonSerialized] private Material m_FallbackLitMaterial;
        [NonSerialized] private Material m_FallbackUnlitMaterial;
        [NonSerialized] private Material m_FallbackMaskMaterial;

        private static bool TryGetRenderer2DResources(out Renderer2DResources resources)
        {
            if (GraphicsSettings.TryGetRenderPipelineSettings<Renderer2DResources>(out resources) && resources != null)
                return true;
            var gs = UniversalRenderPipelineGlobalSettings.Current;
            if (gs != null && gs.TryGetSetting<Renderer2DResources>(out resources) && resources != null)
                return true;
            resources = null;
            return false;
        }

        private static Material ResolvePackageMaterial(Material resourceMat, string packagePath, string shaderName, ref Material fallbackCache)
        {
            if (resourceMat != null && resourceMat.shader != null &&
                !string.Equals(resourceMat.shader.name, "Hidden/InternalErrorShader", StringComparison.Ordinal))
                return resourceMat;
#if UNITY_EDITOR
            var loaded = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(packagePath);
            if (loaded != null && loaded.shader != null &&
                !string.Equals(loaded.shader.name, "Hidden/InternalErrorShader", StringComparison.Ordinal))
                return loaded;
#endif
            if (fallbackCache == null || fallbackCache.shader == null)
            {
                var sh = Shader.Find(shaderName);
                if (sh != null)
                    fallbackCache = new Material(sh) { name = shaderName, hideFlags = HideFlags.HideAndDontSave };
            }
            return fallbackCache;
        }

        internal override Material GetDefaultMaterial(DefaultMaterialType materialType)
        {
            TryGetRenderer2DResources(out var resources);
            switch (materialType)
            {
                case DefaultMaterialType.Sprite:
                case DefaultMaterialType.Particle:
                    switch (m_DefaultMaterialType)
                    {
                        case Renderer2DDefaultMaterialType.Lit:
                            return ResolvePackageMaterial(
                                resources?.defaultLitMaterial,
                                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat",
                                "Universal Render Pipeline/2D/Sprite-Lit-Default",
                                ref m_FallbackLitMaterial);
                        case Renderer2DDefaultMaterialType.Unlit:
                            return ResolvePackageMaterial(
                                resources?.defaultUnlitMaterial,
                                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat",
                                "Universal Render Pipeline/2D/Sprite-Unlit-Default",
                                ref m_FallbackUnlitMaterial);
                        case Renderer2DDefaultMaterialType.Custom:
                            if (m_DefaultCustomMaterial != null && m_DefaultCustomMaterial.shader != null)
                                return m_DefaultCustomMaterial;
                            return ResolvePackageMaterial(
                                resources?.defaultLitMaterial,
                                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat",
                                "Universal Render Pipeline/2D/Sprite-Lit-Default",
                                ref m_FallbackLitMaterial);
                    }
                    break;
                case DefaultMaterialType.SpriteMask:
                    return ResolvePackageMaterial(
                        resources?.defaultMaskMaterial,
                        "Packages/com.unity.render-pipelines.universal/Runtime/Materials/SpriteMask-Default.mat",
                        "Universal Render Pipeline/2D/Sprite-Mask",
                        ref m_FallbackMaskMaterial);
            }
            return null;
        }

        internal override Shader GetDefaultShader()
        {
            // SPEC_PROTOCOLS_ADDENDUM_V6.md §2.2: GetDefaultShader() always resolves to defaultLitMaterial.shader
            TryGetRenderer2DResources(out var resources);
            var litMat = ResolvePackageMaterial(
                resources?.defaultLitMaterial,
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat",
                "Universal Render Pipeline/2D/Sprite-Lit-Default",
                ref m_FallbackLitMaterial);
            if (litMat != null && litMat.shader != null)
                return litMat.shader;
            return Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
        }

        protected override void OnEnable()
        {
            base.OnEnable();
        }

        internal enum Renderer2DDefaultMaterialType { Lit = 0, Unlit = 1, Custom = 2 }
    }
}
