// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Localization.Tables
{
    [Serializable]
    public partial class SequentialIDGenerator : IKeyGenerator
    {
        [NonSerialized]
        private long m_NextId = 1;

        public long NextAvailableId => m_NextId;

        public SequentialIDGenerator()
        {
            m_NextId = 1;
        }

        public SequentialIDGenerator(long startingId)
        {
            m_NextId = startingId <= 0 ? 1 : startingId;
        }

        public long GetNextKey()
        {
            long id = m_NextId++;
            if (id == SharedTableData.EmptyId)
                id = m_NextId++;
            return id;
        }
    }
}
