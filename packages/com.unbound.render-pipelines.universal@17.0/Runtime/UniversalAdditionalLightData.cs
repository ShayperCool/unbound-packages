using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Light))]
    public partial class UniversalAdditionalLightData : MonoBehaviour, ISerializationCallbackReceiver, IAdditionalData
    {
        public static readonly int AdditionalLightsShadowResolutionTierCustom = -1;
        public static readonly int AdditionalLightsShadowResolutionTierLow = 0;
        public static readonly int AdditionalLightsShadowResolutionTierMedium = 1;
        public static readonly int AdditionalLightsShadowResolutionTierHigh = 2;
        public static readonly int AdditionalLightsShadowDefaultResolutionTier = AdditionalLightsShadowResolutionTierHigh;
        public static readonly int AdditionalLightsShadowDefaultCustomResolution = 128;
        public static readonly int AdditionalLightsShadowMinimumResolution = 128;

        [SerializeField]
        private int m_Version = 11;

        [SerializeField]
        private bool m_UsePipelineSettings = true;

        [SerializeField]
        private int m_AdditionalLightsShadowResolutionTier = AdditionalLightsShadowDefaultResolutionTier;

        [SerializeField]
        private LightLayerEnum m_LightLayerMask = LightLayerEnum.LightLayerDefault;

        [SerializeField]
        private uint m_RenderingLayers = 1u;

        [SerializeField]
        private bool m_CustomShadowLayers = false;

        [SerializeField]
        private LightLayerEnum m_ShadowLayerMask = LightLayerEnum.LightLayerDefault;

        [SerializeField]
        private uint m_ShadowRenderingLayers = 1u;

        [SerializeField]
        private Vector2 m_LightCookieSize = Vector2.one;

        [SerializeField]
        private Vector2 m_LightCookieOffset = Vector2.zero;

        [SerializeField]
        private SoftShadowQuality m_SoftShadowQuality = SoftShadowQuality.UsePipelineSettings;

        public bool usePipelineSettings
        {
            get => m_UsePipelineSettings;
            set => m_UsePipelineSettings = value;
        }

        public int additionalLightsShadowResolutionTier => m_AdditionalLightsShadowResolutionTier;

        public LightLayerEnum lightLayerMask
        {
            get => m_LightLayerMask;
            set
            {
                m_LightLayerMask = value;
                m_RenderingLayers = (uint)value;
            }
        }

        public uint renderingLayers
        {
            get => m_RenderingLayers;
            set
            {
                m_RenderingLayers = value;
                m_LightLayerMask = (LightLayerEnum)value;
            }
        }

        public bool customShadowLayers
        {
            get => m_CustomShadowLayers;
            set => m_CustomShadowLayers = value;
        }

        public LightLayerEnum shadowLayerMask
        {
            get => m_ShadowLayerMask;
            set
            {
                m_ShadowLayerMask = value;
                m_ShadowRenderingLayers = (uint)value;
            }
        }

        public uint shadowRenderingLayers
        {
            get => m_ShadowRenderingLayers;
            set
            {
                m_ShadowRenderingLayers = value;
                m_ShadowLayerMask = (LightLayerEnum)value;
            }
        }

        public Vector2 lightCookieSize
        {
            get => m_LightCookieSize;
            set => m_LightCookieSize = value;
        }

        public Vector2 lightCookieOffset
        {
            get => m_LightCookieOffset;
            set => m_LightCookieOffset = value;
        }

        public SoftShadowQuality softShadowQuality
        {
            get => m_SoftShadowQuality;
            set => m_SoftShadowQuality = value;
        }

        public UniversalAdditionalLightData() { }
        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize()
        {
            if (m_Version < 3)
            {
                m_RenderingLayers = (uint)m_LightLayerMask;
                m_ShadowRenderingLayers = (uint)m_ShadowLayerMask;
            }
        }
    }
}
