#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEditor.AddressableAssets.Settings.GroupSchemas
{
    [DisplayName("Resources and Built In Scenes")]
    [Serializable]
    public partial class PlayerDataGroupSchema : AddressableAssetGroupSchema
    {
        [SerializeField]
        [FormerlySerializedAs("m_includeResourcesFolders")]
        internal bool m_IncludeResourcesFolders = true;

        [SerializeField]
        [FormerlySerializedAs("m_includeBuildSettingsScenes")]
        internal bool m_IncludeBuildSettingsScenes = true;

        public bool IncludeBuildSettingsScenes
        {
            get => m_IncludeBuildSettingsScenes;
            set
            {
                m_IncludeBuildSettingsScenes = value;
                SetDirty(true);
            }
        }

        public bool IncludeResourcesFolders
        {
            get => m_IncludeResourcesFolders;
            set
            {
                m_IncludeResourcesFolders = value;
                SetDirty(true);
            }
        }

        public PlayerDataGroupSchema() { }

        public override void OnGUIMultiple(List<AddressableAssetGroupSchema> otherSchemas) { }
    }
}
