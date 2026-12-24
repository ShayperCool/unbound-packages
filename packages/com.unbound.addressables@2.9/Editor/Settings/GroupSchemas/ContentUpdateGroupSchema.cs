#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEditor.AddressableAssets.Settings.GroupSchemas
{
    [DisplayName("Content Update Restriction")]
    [Serializable]
    public partial class ContentUpdateGroupSchema : AddressableAssetGroupSchema
    {
        [SerializeField]
        [FormerlySerializedAs("m_staticContent")]
        internal bool m_StaticContent;

        public bool StaticContent
        {
            get => m_StaticContent;
            set
            {
                m_StaticContent = value;
                SetDirty(true);
            }
        }

        public ContentUpdateGroupSchema() { }

        public override void OnGUIMultiple(List<AddressableAssetGroupSchema> otherSchemas) { }
        public override void OnGUI() { }
    }
}
