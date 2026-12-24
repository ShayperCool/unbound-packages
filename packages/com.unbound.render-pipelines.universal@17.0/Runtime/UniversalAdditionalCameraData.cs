using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

namespace UnityEngine.Rendering.Universal
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public partial class UniversalAdditionalCameraData : MonoBehaviour, ISerializationCallbackReceiver, IAdditionalData
    {
        [SerializeField]
        [FormerlySerializedAs("renderShadows")]
        private bool m_RenderShadows = true;

        [SerializeField]
        private CameraOverrideOption m_RequiresDepthTextureOption = CameraOverrideOption.UsePipelineSettings;

        [SerializeField]
        private CameraOverrideOption m_RequiresOpaqueTextureOption = CameraOverrideOption.UsePipelineSettings;

        [SerializeField]
        private CameraRenderType m_CameraType = CameraRenderType.Base;

        [SerializeField]
        private List<Camera> m_Cameras = new List<Camera>();

        [SerializeField]
        private int m_RendererIndex = -1;

        [SerializeField]
        private LayerMask m_VolumeLayerMask = 1;

        [SerializeField]
        private Transform m_VolumeTrigger;

        [SerializeField]
        private VolumeFrameworkUpdateMode m_VolumeFrameworkUpdateModeOption = VolumeFrameworkUpdateMode.UsePipelineSettings;

        [SerializeField]
        private bool m_RenderPostProcessing = false;

        [SerializeField]
        private AntialiasingMode m_Antialiasing = AntialiasingMode.None;

        [SerializeField]
        private AntialiasingQuality m_AntialiasingQuality = AntialiasingQuality.High;

        [SerializeField]
        private bool m_StopNaN = false;

        [SerializeField]
        private bool m_Dithering = false;

        [SerializeField]
        private bool m_ClearDepth = true;

        [SerializeField]
        private bool m_AllowXRRendering = true;

        [SerializeField]
        private bool m_AllowHDROutput = true;

        [SerializeField]
        private bool m_UseScreenCoordOverride = false;

        [SerializeField]
        private Vector4 m_ScreenSizeOverride = Vector4.zero;

        [SerializeField]
        private Vector4 m_ScreenCoordScaleBias = Vector4.zero;

        [SerializeField]
        [FormerlySerializedAs("requiresDepthTexture")]
        private bool m_RequiresDepthTexture = false;

        [SerializeField]
        [FormerlySerializedAs("requiresColorTexture")]
        private bool m_RequiresColorTexture = false;

        [SerializeField]
        private float m_Version = 2f;

        [SerializeField]
        internal TemporalAA.Settings m_TaaSettings = TemporalAA.Settings.Create();

        [NonSerialized]
        private VolumeStack m_VolumeStack;

        [NonSerialized]
        private bool m_OwnsVolumeStack;

        [NonSerialized]
        private UniversalCameraHistory m_History;

        [NonSerialized]
        private bool m_ResetHistory;

        public float version => m_Version;

        public bool renderShadows
        {
            get => m_RenderShadows;
            set => m_RenderShadows = value;
        }

        public CameraOverrideOption requiresDepthOption
        {
            get => m_RequiresDepthTextureOption;
            set => m_RequiresDepthTextureOption = value;
        }

        public CameraOverrideOption requiresColorOption
        {
            get => m_RequiresOpaqueTextureOption;
            set => m_RequiresOpaqueTextureOption = value;
        }

        public CameraRenderType renderType
        {
            get => m_CameraType;
            set => m_CameraType = value;
        }

        public List<Camera> cameraStack
        {
            get
            {
                if (m_CameraType != CameraRenderType.Base)
                    return null;
                if (m_Cameras == null)
                    m_Cameras = new List<Camera>();
                return m_Cameras;
            }
        }

        public bool clearDepth => m_ClearDepth;

        public bool requiresDepthTexture
        {
            get
            {
                if (m_RequiresDepthTextureOption == CameraOverrideOption.UsePipelineSettings)
                    return UniversalRenderPipeline.asset != null && UniversalRenderPipeline.asset.supportsCameraDepthTexture;
                return m_RequiresDepthTextureOption == CameraOverrideOption.On;
            }
            set => m_RequiresDepthTextureOption = value ? CameraOverrideOption.On : CameraOverrideOption.Off;
        }

        public bool requiresColorTexture
        {
            get
            {
                if (m_RequiresOpaqueTextureOption == CameraOverrideOption.UsePipelineSettings)
                    return UniversalRenderPipeline.asset != null && UniversalRenderPipeline.asset.supportsCameraOpaqueTexture;
                return m_RequiresOpaqueTextureOption == CameraOverrideOption.On;
            }
            set => m_RequiresOpaqueTextureOption = value ? CameraOverrideOption.On : CameraOverrideOption.Off;
        }

        internal int rendererIndex => m_RendererIndex;

        public ScriptableRenderer scriptableRenderer
        {
            get
            {
                var asset = UniversalRenderPipeline.asset;
                if (asset == null)
                    return null;
                return asset.GetRenderer(m_RendererIndex);
            }
        }

        public void SetRenderer(int index)
        {
            m_RendererIndex = index;
        }

        public LayerMask volumeLayerMask
        {
            get => m_VolumeLayerMask;
            set => m_VolumeLayerMask = value;
        }

        public Transform volumeTrigger
        {
            get => m_VolumeTrigger;
            set => m_VolumeTrigger = value;
        }

        internal VolumeFrameworkUpdateMode volumeFrameworkUpdateModeOption
        {
            get => m_VolumeFrameworkUpdateModeOption;
            set => m_VolumeFrameworkUpdateModeOption = value;
        }

        public bool requiresVolumeFrameworkUpdate
        {
            get
            {
                if (m_VolumeFrameworkUpdateModeOption == VolumeFrameworkUpdateMode.UsePipelineSettings)
                {
                    var asset = UniversalRenderPipeline.asset;
                    return asset == null || asset.volumeFrameworkUpdateMode != VolumeFrameworkUpdateMode.ViaScripting;
                }
                return m_VolumeFrameworkUpdateModeOption == VolumeFrameworkUpdateMode.EveryFrame;
            }
        }

        public VolumeStack volumeStack
        {
            get => m_VolumeStack;
            set
            {
                if (m_VolumeStack == value)
                    return;
                DisposeOwnedVolumeStack();
                m_VolumeStack = value;
                m_OwnsVolumeStack = false;
            }
        }

        internal VolumeStack GetOrCreateVolumeStack()
        {
            if (m_VolumeStack == null)
            {
                m_VolumeStack = VolumeManager.instance.CreateStack();
                m_OwnsVolumeStack = true;
            }
            return m_VolumeStack;
        }

        internal void DisposeOwnedVolumeStack()
        {
            if (m_OwnsVolumeStack && m_VolumeStack != null)
            {
                VolumeManager.instance.DestroyStack(m_VolumeStack);
            }
            m_VolumeStack = null;
            m_OwnsVolumeStack = false;
        }

        public bool renderPostProcessing
        {
            get => m_RenderPostProcessing;
            set => m_RenderPostProcessing = value;
        }

        public AntialiasingMode antialiasing
        {
            get => m_Antialiasing;
            set => m_Antialiasing = value;
        }

        public AntialiasingQuality antialiasingQuality
        {
            get => m_AntialiasingQuality;
            set => m_AntialiasingQuality = value;
        }

        public TemporalAA.Settings taaSettings => m_TaaSettings;

        public ICameraHistoryReadAccess history
        {
            get
            {
                if (m_History == null)
                    m_History = new UniversalCameraHistory();
                return m_History;
            }
        }

        public bool resetHistory
        {
            get => m_ResetHistory;
            set => m_ResetHistory = value;
        }

        public bool stopNaN
        {
            get => m_StopNaN;
            set => m_StopNaN = value;
        }

        public bool dithering
        {
            get => m_Dithering;
            set => m_Dithering = value;
        }

        public bool allowXRRendering
        {
            get => m_AllowXRRendering;
            set => m_AllowXRRendering = value;
        }

        public bool allowHDROutput
        {
            get => m_AllowHDROutput;
            set => m_AllowHDROutput = value;
        }

        public bool useScreenCoordOverride
        {
            get => m_UseScreenCoordOverride;
            set => m_UseScreenCoordOverride = value;
        }

        public Vector4 screenSizeOverride
        {
            get => m_ScreenSizeOverride;
            set => m_ScreenSizeOverride = value;
        }

        public Vector4 screenCoordScaleBias
        {
            get => m_ScreenCoordScaleBias;
            set => m_ScreenCoordScaleBias = value;
        }

        public UniversalAdditionalCameraData() { }

        public void OnBeforeSerialize() { }

        public void OnAfterDeserialize()
        {
            if (m_Version <= 1f)
            {
                m_RequiresDepthTextureOption = m_RequiresDepthTexture ? CameraOverrideOption.On : CameraOverrideOption.Off;
                m_RequiresOpaqueTextureOption = m_RequiresColorTexture ? CameraOverrideOption.On : CameraOverrideOption.Off;
                m_Version = 2f;
            }
        }

        public void OnValidate() { }

        public void OnDrawGizmos() { }

        public void OnDestroy()
        {
            DisposeOwnedVolumeStack();
            m_History?.Dispose();
            m_History = null;
        }
    }
}
