// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.Localization.Metadata;

namespace UnityEngine.Localization.Tables
{
    [Serializable]
    internal partial class TableEntryData
    {
        [SerializeField]
        public long m_Id;

        [SerializeField]
        public string m_Localized;

        [SerializeField]
        public MetadataCollection m_Metadata = new MetadataCollection();

        public TableEntryData() { }

        public TableEntryData(long id, string localized)
        {
            m_Id = id;
            m_Localized = localized;
            m_Metadata = new MetadataCollection();
        }
    }
}
