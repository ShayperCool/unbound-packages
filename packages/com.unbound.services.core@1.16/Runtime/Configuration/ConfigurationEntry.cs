using System;
using UnityEngine;

namespace Unity.Services.Core.Configuration
{
    [Serializable]
    internal class ConfigurationEntry
    {
        [SerializeField]
        private string m_Value;

        [SerializeField]
        private bool m_IsReadOnly;

        public string Value => m_Value;
        public bool IsReadOnly => m_IsReadOnly;

        public ConfigurationEntry()
        {
        }

        public ConfigurationEntry(string value, bool isReadOnly = false)
        {
            m_Value = value;
            m_IsReadOnly = isReadOnly;
        }

        public bool TrySetValue(string value)
        {
            if (m_IsReadOnly)
            {
                return false;
            }
            m_Value = value;
            return true;
        }
    }
}
