// Clean-room RenderPipelineGraphicsSettingsContainer storing [SerializeReference] IRenderPipelineGraphicsSettings.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.Rendering
{
    [Serializable]
    public partial class RenderPipelineGraphicsSettingsContainer : ISerializationCallbackReceiver
    {
#if UNITY_EDITOR
        [SerializeField]
        private RenderPipelineGraphicsSettingsCollection m_SettingsList = new RenderPipelineGraphicsSettingsCollection();

        [SerializeField]
        private RenderPipelineGraphicsSettingsCollection m_RuntimeSettings = new RenderPipelineGraphicsSettingsCollection();
#else
        [SerializeField]
        private RenderPipelineGraphicsSettingsCollection m_RuntimeSettings = new RenderPipelineGraphicsSettingsCollection();
#endif

        public RenderPipelineGraphicsSettingsContainer()
        {
#if UNITY_EDITOR
            if (m_SettingsList == null)
                m_SettingsList = new RenderPipelineGraphicsSettingsCollection();
#endif
            if (m_RuntimeSettings == null)
                m_RuntimeSettings = new RenderPipelineGraphicsSettingsCollection();
        }

        public List<IRenderPipelineGraphicsSettings> settingsList
        {
            get
            {
#if UNITY_EDITOR
                if (m_SettingsList == null)
                    m_SettingsList = new RenderPipelineGraphicsSettingsCollection();
                return m_SettingsList.settingsList;
#else
                if (m_RuntimeSettings == null)
                    m_RuntimeSettings = new RenderPipelineGraphicsSettingsCollection();
                return m_RuntimeSettings.settingsList;
#endif
            }
        }

        public void OnBeforeSerialize()
        {
#if UNITY_EDITOR
            if (m_SettingsList == null)
                m_SettingsList = new RenderPipelineGraphicsSettingsCollection();
            if (m_RuntimeSettings == null)
                m_RuntimeSettings = new RenderPipelineGraphicsSettingsCollection();
            var src = m_SettingsList.settingsList;
            var dst = m_RuntimeSettings.settingsList;
            dst.Clear();
            if (src != null)
            {
                for (int i = 0; i < src.Count; i++)
                {
                    var item = src[i];
                    if (item != null && item.isAvailableInPlayerBuild)
                        dst.Add(item);
                }
            }
#endif
        }

        public void OnAfterDeserialize()
        {
#if UNITY_EDITOR
            if (m_SettingsList == null)
                m_SettingsList = new RenderPipelineGraphicsSettingsCollection();
#endif
            if (m_RuntimeSettings == null)
                m_RuntimeSettings = new RenderPipelineGraphicsSettingsCollection();
        }
    }
}
