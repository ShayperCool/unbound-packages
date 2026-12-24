#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEditor.AddressableAssets.Settings
{
    [Serializable]
    public partial class AddressableAssetGroupSchemaSet : ISerializationCallbackReceiver
    {
        [SerializeField]
        [FormerlySerializedAs("m_schemas")]
        internal List<AddressableAssetGroupSchema> m_Schemas = new List<AddressableAssetGroupSchema>();

        [NonSerialized]
        private List<Type> m_Types = new List<Type>();

        public List<AddressableAssetGroupSchema> Schemas => m_Schemas ?? (m_Schemas = new List<AddressableAssetGroupSchema>());
        public List<Type> Types
        {
            get
            {
                SyncTypes();
                return m_Types;
            }
        }

        public AddressableAssetGroupSchemaSet()
        {
            m_Schemas = new List<AddressableAssetGroupSchema>();
            m_Types = new List<Type>();
        }

        private void SyncTypes()
        {
            if (m_Schemas == null)
                m_Schemas = new List<AddressableAssetGroupSchema>();
            if (m_Types == null)
                m_Types = new List<Type>();
            m_Types.Clear();
            for (int i = 0; i < m_Schemas.Count; i++)
            {
                if (m_Schemas[i] != null)
                    m_Types.Add(m_Schemas[i].GetType());
            }
        }

        public AddressableAssetGroupSchema AddSchema(Type type, Func<Type, string> pathFunc)
        {
            if (type == null || !typeof(AddressableAssetGroupSchema).IsAssignableFrom(type))
                return null;
            var existing = GetSchema(type);
            if (existing != null)
                return existing;
            var inst = ScriptableObject.CreateInstance(type) as AddressableAssetGroupSchema;
            if (inst == null)
                return null;
            return AddSchema(inst, pathFunc);
        }

        public AddressableAssetGroupSchema AddSchema(AddressableAssetGroupSchema schema, Func<Type, string> pathFunc)
        {
            if (schema == null)
                return null;
            if (m_Schemas == null)
                m_Schemas = new List<AddressableAssetGroupSchema>();
            var existing = GetSchema(schema.GetType());
            if (existing != null)
                return existing;
            m_Schemas.Add(schema);
            SyncTypes();
            return schema;
        }

        public AddressableAssetGroupSchema GetSchema(Type type)
        {
            if (type == null || m_Schemas == null)
                return null;
            for (int i = 0; i < m_Schemas.Count; i++)
            {
                if (m_Schemas[i] != null && type.IsAssignableFrom(m_Schemas[i].GetType()))
                    return m_Schemas[i];
            }
            return null;
        }

        public bool RemoveSchema(Type type)
        {
            if (type == null || m_Schemas == null)
                return false;
            for (int i = m_Schemas.Count - 1; i >= 0; i--)
            {
                if (m_Schemas[i] != null && m_Schemas[i].GetType() == type)
                {
                    m_Schemas.RemoveAt(i);
                    SyncTypes();
                    return true;
                }
            }
            return false;
        }

        public void ClearSchemas(bool deleteAssets)
        {
            m_Schemas?.Clear();
            m_Types?.Clear();
        }

        public void OnBeforeSerialize() { }

        public void OnAfterDeserialize()
        {
            SyncTypes();
        }
    }
}
