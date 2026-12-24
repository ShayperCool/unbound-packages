// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;

namespace UnityEngine.Localization.Metadata
{
    [Serializable]
    public partial class MetadataCollection : IMetadataCollection
    {
        [SerializeField]
        [SerializeReference]
        private List<IMetadata> m_Items = new List<IMetadata>();

        public bool HasData => m_Items != null && m_Items.Count > 0;

        public IList<IMetadata> MetadataEntries
        {
            get
            {
                if (m_Items == null)
                    m_Items = new List<IMetadata>();
                return m_Items;
            }
        }

        public MetadataCollection()
        {
            m_Items = new List<IMetadata>();
        }

        public void AddMetadata(IMetadata md)
        {
            if (md == null)
                return;
            if (m_Items == null)
                m_Items = new List<IMetadata>();
            if (!m_Items.Contains(md))
                m_Items.Add(md);
        }

        public bool RemoveMetadata(IMetadata md)
        {
            if (m_Items == null || md == null)
                return false;
            return m_Items.Remove(md);
        }

        public bool Contains(IMetadata md)
        {
            return m_Items != null && md != null && m_Items.Contains(md);
        }

        public bool HasMetadata<T>() where T : IMetadata
        {
            if (m_Items == null)
                return false;
            for (int i = 0; i < m_Items.Count; i++)
            {
                if (m_Items[i] is T)
                    return true;
            }
            return false;
        }

        public TObject GetMetadata<TObject>() where TObject : IMetadata
        {
            if (m_Items == null)
                return default;
            for (int i = 0; i < m_Items.Count; i++)
            {
                if (m_Items[i] is TObject typed)
                    return typed;
            }
            return default;
        }

        public IList<TObject> GetMetadatas<TObject>() where TObject : IMetadata
        {
            var result = new List<TObject>();
            GetMetadatas(result);
            return result;
        }

        public void GetMetadatas<TObject>(IList<TObject> foundItems) where TObject : IMetadata
        {
            if (foundItems == null || m_Items == null)
                return;
            for (int i = 0; i < m_Items.Count; i++)
            {
                if (m_Items[i] is TObject typed)
                    foundItems.Add(typed);
            }
        }
    }
}
