// Clean-room Unbound Universal RP (17.0) UniversalRenderPipelineAsset.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace UnityEngine.Rendering.Universal
{
    public partial class UniversalRenderPipelineAsset : RenderPipelineAsset<UniversalRenderPipeline>, ISerializationCallbackReceiver, IGPUResidentRenderPipeline, IProbeVolumeEnabledRenderPipeline, IRenderGraphEnabledRenderPipeline, ISTPEnabledRenderPipeline
    {
        public static readonly int AdditionalLightsDefaultShadowResolutionTierHigh = 1024;
        public static readonly int AdditionalLightsDefaultShadowResolutionTierLow = 256;
        public static readonly int AdditionalLightsDefaultShadowResolutionTierMedium = 512;
        public static readonly string editorResourcesGUID;
        public static readonly string packagePath = "Packages/com.unity.render-pipelines.universal";
        [global::UnityEngine.SerializeField]
        private int k_AssetVersion = 12;
        [global::UnityEngine.SerializeField]
        private int k_AssetPreviousVersion = 12;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.RendererType m_RendererType = global::UnityEngine.Rendering.Universal.RendererType.UniversalRenderer;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.Rendering.Universal.ScriptableRendererData m_RendererData;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.Rendering.Universal.ScriptableRendererData[] m_RendererDataList;
        [global::UnityEngine.SerializeField]
        internal int m_DefaultRendererIndex;
        [global::UnityEngine.SerializeField]
        private bool m_RequireDepthTexture;
        [global::UnityEngine.SerializeField]
        private bool m_RequireOpaqueTexture;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.Downsampling m_OpaqueDownsampling;
        [global::UnityEngine.SerializeField]
        private bool m_SupportsTerrainHoles = true;
        [global::UnityEngine.SerializeField]
        private bool m_SupportsHDR = true;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.HDRColorBufferPrecision m_HDRColorBufferPrecision;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.MsaaQuality m_MSAA = global::UnityEngine.Rendering.Universal.MsaaQuality.Disabled;
        [global::UnityEngine.SerializeField]
        private float m_RenderScale = 1.0f;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.UpscalingFilterSelection m_UpscalingFilter;
        [global::UnityEngine.SerializeField]
        private bool m_FsrOverrideSharpness;
        [global::UnityEngine.SerializeField]
        private float m_FsrSharpness = 0.92f;
        [global::UnityEngine.SerializeField]
        private bool m_EnableLODCrossFade = true;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.LODCrossFadeDitheringType m_LODCrossFadeDitheringType;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.ShEvalMode m_ShEvalMode;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.LightProbeSystem m_LightProbeSystem;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.ProbeVolumeTextureMemoryBudget m_ProbeVolumeMemoryBudget = global::UnityEngine.Rendering.ProbeVolumeTextureMemoryBudget.MemoryBudgetMedium;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.ProbeVolumeBlendingTextureMemoryBudget m_ProbeVolumeBlendingMemoryBudget = global::UnityEngine.Rendering.ProbeVolumeBlendingTextureMemoryBudget.MemoryBudgetMedium;
        [global::UnityEngine.SerializeField]
        [global::UnityEngine.Serialization.FormerlySerializedAs("m_SupportProbeVolumeStreaming")]
        private bool m_SupportProbeVolumeGPUStreaming;
        [global::UnityEngine.SerializeField]
        private bool m_SupportProbeVolumeDiskStreaming;
        [global::UnityEngine.SerializeField]
        private bool m_SupportProbeVolumeScenarios;
        [global::UnityEngine.SerializeField]
        private bool m_SupportProbeVolumeScenarioBlending;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.ProbeVolumeSHBands m_ProbeVolumeSHBands = global::UnityEngine.Rendering.ProbeVolumeSHBands.SphericalHarmonicsL1;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.LightRenderingMode m_MainLightRenderingMode = global::UnityEngine.Rendering.Universal.LightRenderingMode.PerPixel;
        [global::UnityEngine.SerializeField]
        private bool m_MainLightShadowsSupported = true;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.ShadowResolution m_MainLightShadowmapResolution = global::UnityEngine.Rendering.Universal.ShadowResolution._2048;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.LightRenderingMode m_AdditionalLightsRenderingMode = global::UnityEngine.Rendering.Universal.LightRenderingMode.PerPixel;
        [global::UnityEngine.SerializeField]
        private int m_AdditionalLightsPerObjectLimit = 4;
        [global::UnityEngine.SerializeField]
        private bool m_AdditionalLightShadowsSupported = false;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.ShadowResolution m_AdditionalLightsShadowmapResolution = global::UnityEngine.Rendering.Universal.ShadowResolution._2048;
        [global::UnityEngine.SerializeField]
        private int m_AdditionalLightsShadowResolutionTierLow = 256;
        [global::UnityEngine.SerializeField]
        private int m_AdditionalLightsShadowResolutionTierMedium = 512;
        [global::UnityEngine.SerializeField]
        private int m_AdditionalLightsShadowResolutionTierHigh = 1024;
        [global::UnityEngine.SerializeField]
        private bool m_ReflectionProbeBlending;
        [global::UnityEngine.SerializeField]
        private bool m_ReflectionProbeBoxProjection;
        [global::UnityEngine.SerializeField]
        private float m_ShadowDistance = 50.0f;
        [global::UnityEngine.SerializeField]
        private int m_ShadowCascadeCount = 1;
        [global::UnityEngine.SerializeField]
        private float m_Cascade2Split = 0.25f;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Vector2 m_Cascade3Split = new global::UnityEngine.Vector2(0.1f, 0.3f);
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Vector3 m_Cascade4Split = new global::UnityEngine.Vector3(0.067f, 0.2f, 0.467f);
        [global::UnityEngine.SerializeField]
        private float m_CascadeBorder = 0.2f;
        [global::UnityEngine.SerializeField]
        private float m_ShadowDepthBias = 1.0f;
        [global::UnityEngine.SerializeField]
        private float m_ShadowNormalBias = 1.0f;
        [global::UnityEngine.SerializeField]
        private bool m_AnyShadowsSupported = true;
        [global::UnityEngine.SerializeField]
        private bool m_SoftShadowsSupported = true;
        [global::UnityEngine.SerializeField]
        private bool m_ConservativeEnclosingSphere;
        [global::UnityEngine.SerializeField]
        private int m_NumIterationsEnclosingSphere = 64;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.SoftShadowQuality m_SoftShadowQuality = global::UnityEngine.Rendering.Universal.SoftShadowQuality.Medium;
        internal global::UnityEngine.Rendering.Universal.SoftShadowQuality softShadowQuality => m_SoftShadowQuality;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.LightCookieResolution m_AdditionalLightsCookieResolution;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.LightCookieFormat m_AdditionalLightsCookieFormat;
        [global::UnityEngine.SerializeField]
        private bool m_UseSRPBatcher = true;
        [global::UnityEngine.SerializeField]
        private bool m_SupportsDynamicBatching;
        [global::UnityEngine.SerializeField]
        private bool m_MixedLightingSupported = true;
        [global::UnityEngine.SerializeField]
        private bool m_SupportsLightCookies = true;
        [global::UnityEngine.SerializeField]
        private bool m_SupportsLightLayers;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.PipelineDebugLevel m_DebugLevel;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.StoreActionsOptimization m_StoreActionsOptimization;
        [global::UnityEngine.SerializeField]
        private bool m_UseAdaptivePerformance;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.ColorGradingMode m_ColorGradingMode = global::UnityEngine.Rendering.Universal.ColorGradingMode.LowDynamicRange;
        [global::UnityEngine.SerializeField]
        private int m_ColorGradingLutSize = 32;
        [global::UnityEngine.SerializeField]
        private bool m_AllowPostProcessAlphaOutput;
        [global::UnityEngine.SerializeField]
        private bool m_UseFastSRGBLinearConversion;
        [global::UnityEngine.SerializeField]
        private bool m_SupportDataDrivenLensFlare;
        [global::UnityEngine.SerializeField]
        private bool m_SupportScreenSpaceLensFlare;
        [global::UnityEngine.SerializeField]
        [global::UnityEngine.Serialization.FormerlySerializedAs("m_MacroBatcherMode")]
        private global::UnityEngine.Rendering.GPUResidentDrawerMode m_GPUResidentDrawerMode;
        [global::UnityEngine.SerializeField]
        private float m_SmallMeshScreenPercentage;
        [global::UnityEngine.SerializeField]
        private bool m_GPUResidentDrawerEnableOcclusionCullingInCameras;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.ShadowQuality m_ShadowType;
        [global::UnityEngine.SerializeField]
        private bool m_LocalShadowsSupported;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.ShadowResolution m_LocalShadowsAtlasResolution;
        [global::UnityEngine.SerializeField]
        private int m_MaxPixelLights;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.ShadowResolution m_ShadowAtlasResolution;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.VolumeFrameworkUpdateMode m_VolumeFrameworkUpdateMode;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.VolumeProfile m_VolumeProfile;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset.PrefilteringModeMainLightShadows m_PrefilteringModeMainLightShadows;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset.PrefilteringModeAdditionalLights m_PrefilteringModeAdditionalLight;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset.PrefilteringMode m_PrefilteringModeAdditionalLightShadows;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterXRKeywords;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset.PrefilteringMode m_PrefilteringModeForwardPlus;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset.PrefilteringMode m_PrefilteringModeDeferredRendering;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset.PrefilteringMode m_PrefilteringModeScreenSpaceOcclusion;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterDebugKeywords;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterWriteRenderingLayers;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterHDROutput;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterAlphaOutput;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterSSAODepthNormals;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterSSAOSourceDepthLow;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterSSAOSourceDepthMedium;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterSSAOSourceDepthHigh;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterSSAOInterleaved;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterSSAOBlueNoise;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterSSAOSampleCountLow;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterSSAOSampleCountMedium;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterSSAOSampleCountHigh;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterDBufferMRT1;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterDBufferMRT2;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterDBufferMRT3;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterSoftShadowsQualityLow;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterSoftShadowsQualityMedium;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterSoftShadowsQualityHigh;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterSoftShadows;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterScreenCoord;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterNativeRenderPass;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterUseLegacyLightmaps;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterReflectionProbeBlending;
        [global::UnityEngine.SerializeField]
        private bool m_PrefilterReflectionProbeBoxProjection;
        [global::UnityEngine.SerializeField]
        private int m_ShaderVariantLogLevel;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.ShadowCascadesOption m_ShadowCascades;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset.TextureResources m_Textures;

        public const int k_MinLutSize = 16;
        public const int k_MaxLutSize = 65;

        [NonSerialized] private ScriptableRenderer[] m_Renderers;
        [NonSerialized] private Shader m_DefaultShader;
        [NonSerialized] private Material m_DefaultMaterial;
        [NonSerialized] private Material m_Default2DMaterial;
        [NonSerialized] private Material m_Default2DMaskMaterial;
        [NonSerialized] private Material m_DefaultParticleMaterial;
        [NonSerialized] private Material m_DefaultLineMaterial;
        [NonSerialized] private Material m_DefaultTerrainMaterial;
        [NonSerialized] private Material m_DecalMaterial;

        private static readonly string[] s_DefaultLayerNames = new[] { "Default" };

        GPUResidentDrawerSettings IGPUResidentRenderPipeline.gpuResidentDrawerSettings => new GPUResidentDrawerSettings
        {
            mode = m_GPUResidentDrawerMode,
            enableOcclusionCulling = m_GPUResidentDrawerEnableOcclusionCullingInCameras,
            smallMeshScreenPercentage = m_SmallMeshScreenPercentage,
            supportDitheringCrossFade = m_EnableLODCrossFade,
        };

        public LightRenderingMode mainLightRenderingMode => m_MainLightRenderingMode;
        public bool supportsMainLightShadows => m_MainLightShadowsSupported;
        public int mainLightShadowmapResolution
        {
            get => (int)m_MainLightShadowmapResolution;
            set => m_MainLightShadowmapResolution = (ShadowResolution)value;
        }

        public LightRenderingMode additionalLightsRenderingMode => m_AdditionalLightsRenderingMode;
        public int maxAdditionalLightsCount
        {
            get => m_AdditionalLightsPerObjectLimit;
            set => m_AdditionalLightsPerObjectLimit = Mathf.Clamp(value, 0, UniversalRenderPipeline.maxPerObjectLights);
        }
        public bool supportsAdditionalLightShadows => m_AdditionalLightShadowsSupported;
        public int additionalLightsShadowmapResolution
        {
            get => (int)m_AdditionalLightsShadowmapResolution;
            set => m_AdditionalLightsShadowmapResolution = (ShadowResolution)value;
        }
        public int additionalLightsShadowResolutionTierLow => m_AdditionalLightsShadowResolutionTierLow;
        public int additionalLightsShadowResolutionTierMedium => m_AdditionalLightsShadowResolutionTierMedium;
        public int additionalLightsShadowResolutionTierHigh => m_AdditionalLightsShadowResolutionTierHigh;

        public bool supportsCameraDepthTexture
        {
            get => m_RequireDepthTexture;
            set => m_RequireDepthTexture = value;
        }
        public bool supportsCameraOpaqueTexture
        {
            get => m_RequireOpaqueTexture;
            set => m_RequireOpaqueTexture = value;
        }
        public Downsampling opaqueDownsampling => m_OpaqueDownsampling;
        public bool supportsTerrainHoles => m_SupportsTerrainHoles;

        public bool supportsHDR
        {
            get => m_SupportsHDR;
            set => m_SupportsHDR = value;
        }
        public HDRColorBufferPrecision hdrColorBufferPrecision
        {
            get => m_HDRColorBufferPrecision;
            set => m_HDRColorBufferPrecision = value;
        }
        public int msaaSampleCount
        {
            get => (int)m_MSAA;
            set => m_MSAA = (MsaaQuality)(value <= 1 ? 1 : (value <= 2 ? 2 : (value <= 4 ? 4 : 8)));
        }
        public float renderScale
        {
            get => m_RenderScale;
            set => m_RenderScale = Mathf.Clamp(value, UniversalRenderPipeline.minRenderScale, UniversalRenderPipeline.maxRenderScale);
        }
        public UpscalingFilterSelection upscalingFilter
        {
            get => m_UpscalingFilter;
            set => m_UpscalingFilter = value;
        }
        public bool fsrOverrideSharpness { get => m_FsrOverrideSharpness; set => m_FsrOverrideSharpness = value; }
        public float fsrSharpness { get => m_FsrSharpness; set => m_FsrSharpness = value; }
        public bool enableLODCrossFade => m_EnableLODCrossFade;
        public LODCrossFadeDitheringType lodCrossFadeDitheringType => m_LODCrossFadeDitheringType;
        public ShEvalMode shEvalMode => m_ShEvalMode;
        public LightProbeSystem lightProbeSystem => m_LightProbeSystem;
        public ProbeVolumeTextureMemoryBudget probeVolumeMemoryBudget => m_ProbeVolumeMemoryBudget;
        public ProbeVolumeBlendingTextureMemoryBudget probeVolumeBlendingMemoryBudget => m_ProbeVolumeBlendingMemoryBudget;
        public ProbeVolumeSHBands probeVolumeSHBands => m_ProbeVolumeSHBands;
        public ProbeVolumeSHBands maxSHBands => m_ProbeVolumeSHBands;
        public ProbeVolumeSceneData probeVolumeSceneData => null;
        public bool supportProbeVolume => m_LightProbeSystem == LightProbeSystem.ProbeVolumes;
        public bool supportProbeVolumeStreaming => m_SupportProbeVolumeGPUStreaming;
        public bool supportProbeVolumeGPUStreaming => m_SupportProbeVolumeGPUStreaming;
        public bool supportProbeVolumeDiskStreaming => m_SupportProbeVolumeDiskStreaming;
        public bool supportProbeVolumeScenarios => m_SupportProbeVolumeScenarios;
        public bool supportProbeVolumeScenarioBlending => m_SupportProbeVolumeScenarioBlending;

        public bool reflectionProbeBlending => m_ReflectionProbeBlending;
        public bool reflectionProbeBoxProjection => m_ReflectionProbeBoxProjection;

        public float shadowDistance
        {
            get => m_ShadowDistance;
            set => m_ShadowDistance = Mathf.Max(0f, value);
        }
        public int shadowCascadeCount
        {
            get => m_ShadowCascadeCount;
            set => m_ShadowCascadeCount = Mathf.Clamp(value, 1, 4);
        }
        public ShadowCascadesOption shadowCascadeOption
        {
            get => m_ShadowCascades;
            set => m_ShadowCascades = value;
        }
        public float cascade2Split { get => m_Cascade2Split; set => m_Cascade2Split = value; }
        public Vector2 cascade3Split { get => m_Cascade3Split; set => m_Cascade3Split = value; }
        public Vector3 cascade4Split { get => m_Cascade4Split; set => m_Cascade4Split = value; }
        public float cascadeBorder { get => m_CascadeBorder; set => m_CascadeBorder = value; }
        public float shadowDepthBias { get => m_ShadowDepthBias; set => m_ShadowDepthBias = value; }
        public float shadowNormalBias { get => m_ShadowNormalBias; set => m_ShadowNormalBias = value; }
        public bool supportsSoftShadows => m_SoftShadowsSupported;
        public bool conservativeEnclosingSphere { get => m_ConservativeEnclosingSphere; set => m_ConservativeEnclosingSphere = value; }
        public int numIterationsEnclosingSphere { get => m_NumIterationsEnclosingSphere; set => m_NumIterationsEnclosingSphere = value; }

        public bool useSRPBatcher { get => m_UseSRPBatcher; set => m_UseSRPBatcher = value; }
        public bool supportsDynamicBatching { get => m_SupportsDynamicBatching; set => m_SupportsDynamicBatching = value; }
        public bool supportsMixedLighting => m_MixedLightingSupported;
        public bool supportsLightCookies => m_SupportsLightCookies;
        public bool supportsLightLayers => m_SupportsLightLayers;
        public bool useRenderingLayers => m_SupportsLightLayers;
        public PipelineDebugLevel debugLevel => m_DebugLevel;
        public StoreActionsOptimization storeActionsOptimization { get => m_StoreActionsOptimization; set => m_StoreActionsOptimization = value; }
        public bool useAdaptivePerformance { get => m_UseAdaptivePerformance; set => m_UseAdaptivePerformance = value; }
        public ColorGradingMode colorGradingMode { get => m_ColorGradingMode; set => m_ColorGradingMode = value; }
        public int colorGradingLutSize { get => m_ColorGradingLutSize; set => m_ColorGradingLutSize = Mathf.Clamp(value, 16, 65); }
        public bool allowPostProcessAlphaOutput => m_AllowPostProcessAlphaOutput;
        public bool useFastSRGBLinearConversion => m_UseFastSRGBLinearConversion;
        public bool supportDataDrivenLensFlare => m_SupportDataDrivenLensFlare;
        public bool supportScreenSpaceLensFlare => m_SupportScreenSpaceLensFlare;
        public GPUResidentDrawerMode gpuResidentDrawerMode { get => m_GPUResidentDrawerMode; set => m_GPUResidentDrawerMode = value; }
        public float smallMeshScreenPercentage { get => m_SmallMeshScreenPercentage; set => m_SmallMeshScreenPercentage = value; }
        public bool gpuResidentDrawerEnableOcclusionCullingInCameras { get => m_GPUResidentDrawerEnableOcclusionCullingInCameras; set => m_GPUResidentDrawerEnableOcclusionCullingInCameras = value; }
        public VolumeFrameworkUpdateMode volumeFrameworkUpdateMode => m_VolumeFrameworkUpdateMode;
        public VolumeProfile volumeProfile { get => m_VolumeProfile; set => m_VolumeProfile = value; }
        public ShaderVariantLogLevel shaderVariantLogLevel { get => (ShaderVariantLogLevel)m_ShaderVariantLogLevel; set => m_ShaderVariantLogLevel = (int)value; }
        public TextureResources textures => m_Textures;
        public bool isImmediateModeSupported => true;
        public bool isStpUsed => m_UpscalingFilter == UpscalingFilterSelection.STP;
        public bool enableRenderGraph => true;
        public override string renderPipelineShaderTag => UniversalRenderPipeline.k_ShaderTagName;
        protected override bool requiresCompatibleRenderPipelineGlobalSettings => false;
        public string[] lightLayerMaskNames => s_DefaultLayerNames;
        public override string[] renderingLayerMaskNames => s_DefaultLayerNames;
        public override string[] prefixedRenderingLayerMaskNames => s_DefaultLayerNames;

        private static bool TryGetEditorMaterials(out UniversalRenderPipelineEditorMaterials mats)
        {
            if (GraphicsSettings.TryGetRenderPipelineSettings<UniversalRenderPipelineEditorMaterials>(out mats) && mats != null)
                return true;
            var gs = UniversalRenderPipelineGlobalSettings.Current;
            if (gs != null && gs.TryGetSetting<UniversalRenderPipelineEditorMaterials>(out mats) && mats != null)
                return true;
            mats = null;
            return false;
        }

        private static bool TryGetEditorShaders(out UniversalRenderPipelineEditorShaders shaders)
        {
            if (GraphicsSettings.TryGetRenderPipelineSettings<UniversalRenderPipelineEditorShaders>(out shaders) && shaders != null)
                return true;
            var gs = UniversalRenderPipelineGlobalSettings.Current;
            if (gs != null && gs.TryGetSetting<UniversalRenderPipelineEditorShaders>(out shaders) && shaders != null)
                return true;
            shaders = null;
            return false;
        }

        private static bool IsValidMaterial(Material m) =>
            m != null && m.shader != null && !string.Equals(m.shader.name, "Hidden/InternalErrorShader", StringComparison.Ordinal);

        internal ScriptableRendererData scriptableRendererData
        {
            get
            {
                if (m_RendererDataList != null && m_DefaultRendererIndex >= 0 && m_DefaultRendererIndex < m_RendererDataList.Length && m_RendererDataList[m_DefaultRendererIndex] != null)
                    return m_RendererDataList[m_DefaultRendererIndex];
                if (m_RendererDataList != null && m_RendererDataList.Length > 0 && m_RendererDataList[0] != null)
                    return m_RendererDataList[0];
                return m_RendererData;
            }
        }

        internal Material GetMaterial(DefaultMaterialType materialType)
        {
            var rd = scriptableRendererData;
            if (rd != null)
            {
                var rdMat = rd.GetDefaultMaterial(materialType);
                if (IsValidMaterial(rdMat))
                    return rdMat;
            }

            if (TryGetEditorMaterials(out var editorMats))
            {
                Material candidate = null;
                switch (materialType)
                {
                    case DefaultMaterialType.Standard: candidate = editorMats.defaultMaterial; break;
                    case DefaultMaterialType.Particle: candidate = editorMats.defaultParticleMaterial; break;
                    case DefaultMaterialType.Line: candidate = editorMats.defaultLineMaterial; break;
                    case DefaultMaterialType.Terrain: candidate = editorMats.defaultTerrainMaterial; break;
                    case DefaultMaterialType.Sprite: candidate = editorMats.defaultSpriteMaterial; break;
                    case DefaultMaterialType.Decal: candidate = editorMats.defaultDecalMaterial; break;
                }
                if (IsValidMaterial(candidate))
                    return candidate;
            }

            return null;
        }

        public override Shader defaultShader
        {
            get
            {
                var rd = scriptableRendererData;
                if (rd != null)
                {
                    var rdShader = rd.GetDefaultShader();
                    if (rdShader != null)
                        return rdShader;
                }
                if (m_DefaultShader == null)
                    m_DefaultShader = Shader.Find("Universal Render Pipeline/Lit");
                return m_DefaultShader;
            }
        }

        public override Material defaultMaterial
        {
            get
            {
                var resolved = GetMaterial(DefaultMaterialType.Standard);
                if (IsValidMaterial(resolved))
                    return resolved;
                if (m_DefaultMaterial == null && defaultShader != null)
                    m_DefaultMaterial = new Material(defaultShader) { name = "Lit" };
                return m_DefaultMaterial;
            }
        }

        public override Material default2DMaterial
        {
            get
            {
                var resolved = GetMaterial(DefaultMaterialType.Sprite);
                if (IsValidMaterial(resolved))
                    return resolved;
                if (m_Default2DMaterial == null)
                {
                    var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
                    if (sh != null) m_Default2DMaterial = new Material(sh) { name = "Sprite-Lit-Default" };
                }
                return m_Default2DMaterial;
            }
        }

        public override Material default2DMaskMaterial
        {
            get
            {
                var resolved = GetMaterial(DefaultMaterialType.SpriteMask);
                if (IsValidMaterial(resolved))
                    return resolved;
                if (m_Default2DMaskMaterial == null)
                {
                    var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Mask");
                    if (sh != null) m_Default2DMaskMaterial = new Material(sh) { name = "SpriteMask-Default" };
                }
                return m_Default2DMaskMaterial;
            }
        }

        public override Material defaultParticleMaterial
        {
            get
            {
                var resolved = GetMaterial(DefaultMaterialType.Particle);
                if (IsValidMaterial(resolved))
                    return resolved;
                if (m_DefaultParticleMaterial == null)
                {
                    var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                    if (sh != null) m_DefaultParticleMaterial = new Material(sh) { name = "ParticlesUnlit" };
                }
                return m_DefaultParticleMaterial;
            }
        }

        public override Material defaultLineMaterial
        {
            get
            {
                var resolved = GetMaterial(DefaultMaterialType.Line);
                if (IsValidMaterial(resolved))
                    return resolved;
                return defaultParticleMaterial;
            }
        }

        public override Material defaultTerrainMaterial
        {
            get
            {
                var resolved = GetMaterial(DefaultMaterialType.Terrain);
                if (IsValidMaterial(resolved))
                    return resolved;
                if (m_DefaultTerrainMaterial == null)
                {
                    var sh = Shader.Find("Universal Render Pipeline/Terrain/Lit");
                    if (sh != null) m_DefaultTerrainMaterial = new Material(sh) { name = "TerrainLit" };
                }
                return m_DefaultTerrainMaterial;
            }
        }

        public Material decalMaterial
        {
            get
            {
                var resolved = GetMaterial(DefaultMaterialType.Decal);
                if (IsValidMaterial(resolved))
                    return resolved;
                if (m_DecalMaterial == null)
                {
                    var sh = Shader.Find("Universal Render Pipeline/Unlit");
                    if (sh != null) m_DecalMaterial = new Material(sh) { name = "Decal" };
                }
                return m_DecalMaterial;
            }
        }

        public override Shader autodeskInteractiveShader => TryGetEditorShaders(out var s) && s.autodeskInteractive != null ? s.autodeskInteractive : defaultShader;
        public override Shader autodeskInteractiveTransparentShader => TryGetEditorShaders(out var s) && s.autodeskInteractiveTransparent != null ? s.autodeskInteractiveTransparent : defaultShader;
        public override Shader autodeskInteractiveMaskedShader => TryGetEditorShaders(out var s) && s.autodeskInteractiveMasked != null ? s.autodeskInteractiveMasked : defaultShader;
        public override Shader terrainDetailLitShader => TryGetEditorShaders(out var s) && s.terrainDetailLit != null ? s.terrainDetailLit : Shader.Find("Hidden/TerrainEngine/Details/UniversalPipeline/Vertexlit");
        public override Shader terrainDetailGrassShader => TryGetEditorShaders(out var s) && s.terrainDetailGrass != null ? s.terrainDetailGrass : Shader.Find("Hidden/TerrainEngine/Details/UniversalPipeline/WavingDoublePass");
        public override Shader terrainDetailGrassBillboardShader => TryGetEditorShaders(out var s) && s.terrainDetailGrassBillboard != null ? s.terrainDetailGrassBillboard : Shader.Find("Hidden/TerrainEngine/Details/UniversalPipeline/BillboardWavingDoublePass");
        public override Shader defaultSpeedTree7Shader => TryGetEditorShaders(out var s) && s.defaultSpeedTree7Shader != null ? s.defaultSpeedTree7Shader : Shader.Find("Universal Render Pipeline/Nature/SpeedTree7");
        public override Shader defaultSpeedTree8Shader => TryGetEditorShaders(out var s) && s.defaultSpeedTree8Shader != null ? s.defaultSpeedTree8Shader : Shader.Find("Universal Render Pipeline/Nature/SpeedTree8");
        public override Shader defaultSpeedTree9Shader => TryGetEditorShaders(out var s) && s.defaultSpeedTree9Shader != null ? s.defaultSpeedTree9Shader : Shader.Find("Universal Render Pipeline/Nature/SpeedTree9_URP");

        public ReadOnlySpan<ScriptableRendererData> rendererDataList => m_RendererDataList;

        public ReadOnlySpan<ScriptableRenderer> renderers
        {
            get
            {
                EnsureRenderersCreated();
                return m_Renderers;
            }
        }

        public ScriptableRenderer scriptableRenderer => GetRenderer(m_DefaultRendererIndex);

        public ScriptableRenderer GetRenderer(int index)
        {
            EnsureRenderersCreated();
            if (m_Renderers == null || m_Renderers.Length == 0)
                return null;
            if (index == -1)
                index = m_DefaultRendererIndex;
            if (index < 0 || index >= m_Renderers.Length)
                index = m_DefaultRendererIndex;
            if (index < 0 || index >= m_Renderers.Length)
                return null;

            var data = m_RendererDataList != null && index < m_RendererDataList.Length ? m_RendererDataList[index] : null;
            if (data != null && (m_Renderers[index] == null || data.isInvalidated))
            {
                m_Renderers[index]?.Dispose();
                m_Renderers[index] = data.InternalCreateRenderer();
            }
            return m_Renderers[index];
        }

        private void EnsureRenderersCreated()
        {
            if (m_RendererDataList == null || m_RendererDataList.Length == 0)
            {
                if (m_RendererData != null)
                    m_RendererDataList = new[] { m_RendererData };
                else
                    return;
            }

            if (m_Renderers == null || m_Renderers.Length != m_RendererDataList.Length)
            {
                DisposeRenderers();
                m_Renderers = new ScriptableRenderer[m_RendererDataList.Length];
                for (int i = 0; i < m_RendererDataList.Length; i++)
                {
                    var data = m_RendererDataList[i];
                    if (data != null)
                        m_Renderers[i] = data.InternalCreateRenderer();
                }
            }
        }

        internal void DisposeRenderers()
        {
            if (m_Renderers != null)
            {
                for (int i = 0; i < m_Renderers.Length; i++)
                {
                    m_Renderers[i]?.Dispose();
                    m_Renderers[i] = null;
                }
                m_Renderers = null;
            }
        }

        public UniversalRenderPipelineAsset() { }

        public static UniversalRenderPipelineAsset Create(ScriptableRendererData rendererData = null)
        {
            var instance = CreateInstance<UniversalRenderPipelineAsset>();
            if (rendererData == null)
                rendererData = CreateInstance<UniversalRendererData>();
            instance.m_RendererDataList = new[] { rendererData };
            instance.m_DefaultRendererIndex = 0;
            instance.m_RenderScale = 1.0f;
            instance.m_MSAA = MsaaQuality.Disabled;
            instance.m_SupportsHDR = true;
            instance.m_MainLightRenderingMode = LightRenderingMode.PerPixel;
            instance.m_MainLightShadowsSupported = true;
            instance.m_MainLightShadowmapResolution = ShadowResolution._2048;
            instance.m_AdditionalLightsRenderingMode = LightRenderingMode.PerPixel;
            instance.m_AdditionalLightsPerObjectLimit = 4;
            instance.m_ShadowDistance = 50f;
            instance.m_ShadowCascadeCount = 1;
            instance.m_UseSRPBatcher = true;
            instance.m_ColorGradingLutSize = 32;
            return instance;
        }

        protected override RenderPipeline CreatePipeline()
        {
            EnsureRenderersCreated();
            return new UniversalRenderPipeline(this);
        }

        protected override void EnsureGlobalSettings() { }

        public bool IsGPUResidentDrawerSupportedBySRP(out string message, out LogType severity)
        {
            message = string.Empty;
            severity = LogType.Log;
            return false;
        }

        public ScriptableRendererData LoadBuiltinRendererData(RendererType type = RendererType.UniversalRenderer)
        {
            return CreateInstance<UniversalRendererData>();
        }

        public void OnBeforeSerialize() { }

        public void OnAfterDeserialize()
        {
            if (m_RenderScale <= 0f) m_RenderScale = 1f;
            m_RenderScale = Mathf.Clamp(m_RenderScale, UniversalRenderPipeline.minRenderScale, UniversalRenderPipeline.maxRenderScale);
            if ((int)m_MSAA <= 0) m_MSAA = MsaaQuality.Disabled;
            if (m_ShadowCascadeCount < 1) m_ShadowCascadeCount = 1;
            if (m_ShadowCascadeCount > 4) m_ShadowCascadeCount = 4;
            if (m_ColorGradingLutSize < 16) m_ColorGradingLutSize = 32;
        }

        protected override void OnDisable()
        {
            DisposeRenderers();
            DestroyCachedMaterial(ref m_DefaultMaterial);
            DestroyCachedMaterial(ref m_Default2DMaterial);
            DestroyCachedMaterial(ref m_Default2DMaskMaterial);
            DestroyCachedMaterial(ref m_DefaultParticleMaterial);
            DestroyCachedMaterial(ref m_DefaultTerrainMaterial);
            DestroyCachedMaterial(ref m_DecalMaterial);
            base.OnDisable();
        }

        private static void DestroyCachedMaterial(ref Material mat)
        {
            if (mat != null)
            {
                CoreUtils.Destroy(mat);
                mat = null;
            }
        }

        [Serializable]
        internal partial class CreateUniversalPipelineAsset { }

        internal enum PrefilteringMode { Remove = 0, Select = 1, SelectOnly = 2 }
        internal enum PrefilteringModeAdditionalLights { Remove = 0, SelectVertex = 1, SelectVertexAndPixel = 2, SelectVertexAndPixelOnly = 3 }
        internal enum PrefilteringModeMainLightShadows { Remove = 0, SelectMainLight = 1, SelectMainLightAndOff = 2, SelectMainLightAndCascades = 3, SelectAll = 4 }

        [Serializable]
        public sealed partial class TextureResources
        {
            public Texture2D bayerMatrixTex;
            public Texture2D blueNoise64LTex;
            public TextureResources() { }
            public bool NeedsReload() => bayerMatrixTex == null || blueNoise64LTex == null;
        }
    }
}
