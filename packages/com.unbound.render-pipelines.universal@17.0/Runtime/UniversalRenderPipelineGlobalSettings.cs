using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

namespace UnityEngine.Rendering.Universal
{
    [Serializable]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    internal partial class UniversalRenderPipelineGlobalSettings :
        RenderPipelineGlobalSettings<UniversalRenderPipelineGlobalSettings, UniversalRenderPipeline>,
        ISerializationCallbackReceiver
    {
        [SerializeField]
        internal URPShaderStrippingSetting m_URPShaderStrippingSetting = new URPShaderStrippingSetting();
        [SerializeField]
        internal global::UnityEngine.Rendering.ShaderVariantLogLevel m_ShaderVariantLogLevel;
        [SerializeField]
        internal bool m_ExportShaderVariants = true;
        [SerializeField]
        internal bool m_StripDebugVariants = true;
        [SerializeField]
        internal bool m_StripUnusedPostProcessingVariants;
        [SerializeField]
        internal bool m_StripUnusedVariants = true;
        [SerializeField]
        internal bool m_StripScreenCoordOverrideVariants = true;
        public bool supportRuntimeDebugDisplay;
        [SerializeField]
        internal bool m_EnableRenderGraph;
        [SerializeField]
        private RenderPipelineGraphicsSettingsContainer m_Settings = new RenderPipelineGraphicsSettingsContainer();
        [NonSerialized]
        private List<IRenderPipelineGraphicsSettings> m_FallbackSettingsList;
        [SerializeField]
        [FormerlySerializedAs("k_AssetVersion")]
        internal int m_AssetVersion = 8;
        [SerializeField]
        [FormerlySerializedAs("m_DefaultVolumeProfile")]
        internal VolumeProfile m_ObsoleteDefaultVolumeProfile;
        [SerializeField]
        internal string[] m_RenderingLayerNames = new[] { "Default" };
        [SerializeField]
        private uint m_ValidRenderingLayers;
        public string lightLayerName0;
        public string lightLayerName1;
        public string lightLayerName2;
        public string lightLayerName3;
        public string lightLayerName4;
        public string lightLayerName5;
        public string lightLayerName6;
        public string lightLayerName7;

        protected override List<IRenderPipelineGraphicsSettings> settingsList
        {
            get
            {
                if (m_Settings == null)
                    m_Settings = new RenderPipelineGraphicsSettingsContainer();
                var list = m_Settings.settingsList;
                if (list != null)
                    return list;
                if (m_FallbackSettingsList == null)
                    m_FallbackSettingsList = new List<IRenderPipelineGraphicsSettings>();
                return m_FallbackSettingsList;
            }
        }

        public override void OnBeforeSerialize()
        {
            base.OnBeforeSerialize();
        }

        public override void OnAfterDeserialize()
        {
            base.OnAfterDeserialize();
        }

        internal static UniversalRenderPipelineGlobalSettings Current
            => GraphicsSettings.GetSettingsForRenderPipeline<UniversalRenderPipeline>() as UniversalRenderPipelineGlobalSettings;

        internal VolumeProfile GetDefaultVolumeProfile()
        {
            if (TryGetSetting<URPDefaultVolumeProfileSettings>(out var dvp) && dvp != null && dvp.volumeProfile != null)
                return dvp.volumeProfile;
            return m_ObsoleteDefaultVolumeProfile;
        }

        internal bool TryGetSetting<T>(out T setting) where T : class, IRenderPipelineGraphicsSettings
        {
            if (TryGet(typeof(T), out var raw) && raw is T typed)
            {
                setting = typed;
                return true;
            }
            var list = settingsList;
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] is T found)
                    {
                        setting = found;
                        return true;
                    }
                }
            }
            setting = null;
            return false;
        }
    }
}
