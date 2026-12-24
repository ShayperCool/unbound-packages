// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Notifications
{
    [Serializable]
    internal class NotificationSettingsCollection
    {
        [SerializeField, FormerlySerializedAs("keys")]
        private List<string> m_Keys = new List<string>();

        [SerializeField, FormerlySerializedAs("values")]
        private List<string> m_Values = new List<string>();

        private void EnsureLists()
        {
            if (m_Keys == null)
                m_Keys = new List<string>();
            if (m_Values == null)
                m_Values = new List<string>();
            while (m_Values.Count < m_Keys.Count)
                m_Values.Add(string.Empty);
        }

        public bool TryGetValue(string key, out string value)
        {
            if (key == null || m_Keys == null || m_Values == null)
            {
                value = null;
                return false;
            }

            int count = Math.Min(m_Keys.Count, m_Values.Count);
            for (int i = 0; i < count; i++)
            {
                if (string.Equals(m_Keys[i], key, StringComparison.Ordinal))
                {
                    value = m_Values[i];
                    return true;
                }
            }

            value = null;
            return false;
        }

        public void SetValue(string key, string value)
        {
            if (string.IsNullOrEmpty(key))
                return;

            EnsureLists();
            for (int i = 0; i < m_Keys.Count; i++)
            {
                if (string.Equals(m_Keys[i], key, StringComparison.Ordinal))
                {
                    m_Values[i] = value ?? string.Empty;
                    return;
                }
            }

            m_Keys.Add(key);
            m_Values.Add(value ?? string.Empty);
        }

        public bool GetBool(string key, bool defaultValue)
        {
            if (TryGetValue(key, out string raw) && bool.TryParse(raw, out bool parsed))
                return parsed;
            return defaultValue;
        }

        public void SetBool(string key, bool value)
        {
            SetValue(key, value ? "True" : "False");
        }

        public int GetInt(string key, int defaultValue)
        {
            if (TryGetValue(key, out string raw) &&
                int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                return parsed;
            }
            return defaultValue;
        }

        public void SetInt(string key, int value)
        {
            SetValue(key, value.ToString(CultureInfo.InvariantCulture));
        }

        public string GetString(string key, string defaultValue)
        {
            if (TryGetValue(key, out string raw))
                return raw;
            return defaultValue;
        }
    }
}
