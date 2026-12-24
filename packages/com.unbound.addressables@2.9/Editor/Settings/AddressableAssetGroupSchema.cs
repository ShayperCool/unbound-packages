#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEditor.AddressableAssets.Settings
{
    public partial class AddressableAssetGroupSchema : ScriptableObject
    {
        [SerializeField]
        [FormerlySerializedAs("m_group")]
        internal AddressableAssetGroup m_Group;

        public AddressableAssetGroup Group
        {
            get => m_Group;
            internal set
            {
                m_Group = value;
                OnSetGroup(m_Group);
            }
        }

        public AddressableAssetGroupSchema() { }

        public static int Compare(AddressableAssetGroupSchema x, AddressableAssetGroupSchema y)
        {
            if (x == null && y == null) return 0;
            if (x == null) return -1;
            if (y == null) return 1;
            return string.Compare(x.GetType().Name, y.GetType().Name, StringComparison.Ordinal);
        }

        public virtual void OnGUIMultiple(List<AddressableAssetGroupSchema> otherSchemas) { }
        public virtual void OnGUI() { }
        protected virtual void OnSetGroup(AddressableAssetGroup group) { }
        public virtual void ShowAllProperties() { }
        protected void ShowMixedValue(SerializedProperty property, List<AddressableAssetGroupSchema> otherSchemas, Type type, string propertyName) { }

        protected void SetDirty(bool postEvent)
        {
            if (m_Group != null)
                m_Group.SetDirty(AddressableAssetSettings.ModificationEvent.GroupSchemaModified, this, postEvent, false);
        }
    }
}
