// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.SettingsManagement
{
    /// <summary>
    /// Serializable type-scoped key-value store backed by <see cref="ISerializationCallbackReceiver"/>.
    /// </summary>
    [Serializable]
    internal sealed class SettingsDictionary : ISerializationCallbackReceiver
    {
        [Serializable]
        internal struct SettingsKeyValuePair
        {
            public string type;
            public string key;
            public string value;
        }

        [SerializeField]
        List<SettingsKeyValuePair> m_DictionaryValues = new List<SettingsKeyValuePair>();

        readonly Dictionary<Type, Dictionary<string, string>> m_Dictionary =
            new Dictionary<Type, Dictionary<string, string>>();

        public void Set<T>(string key, T value)
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentNullException(nameof(key));

            Type targetType = typeof(T);
            if (!m_Dictionary.TryGetValue(targetType, out var entries))
            {
                entries = new Dictionary<string, string>();
                m_Dictionary[targetType] = entries;
            }

            entries[key] = ValueWrapper<T>.Serialize(value);
        }

        public T Get<T>(string key, T fallback = default(T))
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentNullException(nameof(key));

            if (!m_Dictionary.TryGetValue(typeof(T), out var entries) ||
                !entries.TryGetValue(key, out string rawJson))
            {
                return fallback;
            }

            try
            {
                return ValueWrapper<T>.Deserialize(rawJson);
            }
            catch
            {
                return fallback;
            }
        }

        public bool ContainsKey<T>(string key)
        {
            if (string.IsNullOrEmpty(key))
                return false;

            return m_Dictionary.TryGetValue(typeof(T), out var entries) && entries.ContainsKey(key);
        }

        public void Remove<T>(string key)
        {
            if (string.IsNullOrEmpty(key))
                return;

            Type targetType = typeof(T);
            if (!m_Dictionary.TryGetValue(targetType, out var entries))
                return;

            entries.Remove(key);
            if (entries.Count == 0)
                m_Dictionary.Remove(targetType);
        }

        public void OnBeforeSerialize()
        {
            if (m_DictionaryValues == null)
                m_DictionaryValues = new List<SettingsKeyValuePair>();
            else
                m_DictionaryValues.Clear();

            if (m_Dictionary.Count == 0)
                return;

            int totalEntries = 0;
            foreach (var typeBucket in m_Dictionary)
                totalEntries += typeBucket.Value.Count;

            if (m_DictionaryValues.Capacity < totalEntries)
                m_DictionaryValues.Capacity = totalEntries;

            foreach (var typeBucket in m_Dictionary)
            {
                string typeName = typeBucket.Key.AssemblyQualifiedName;
                foreach (var kvp in typeBucket.Value)
                {
                    m_DictionaryValues.Add(new SettingsKeyValuePair
                    {
                        type = typeName,
                        key = kvp.Key,
                        value = kvp.Value
                    });
                }
            }
        }

        public void OnAfterDeserialize()
        {
            m_Dictionary.Clear();
            if (m_DictionaryValues == null || m_DictionaryValues.Count == 0)
                return;

            string lastTypeName = null;
            Dictionary<string, string> lastEntries = null;

            for (int i = 0; i < m_DictionaryValues.Count; i++)
            {
                var entry = m_DictionaryValues[i];
                if (string.IsNullOrEmpty(entry.type) || string.IsNullOrEmpty(entry.key))
                    continue;

                Dictionary<string, string> entries;
                if (lastEntries != null && string.Equals(entry.type, lastTypeName, StringComparison.Ordinal))
                {
                    entries = lastEntries;
                }
                else
                {
                    Type resolvedType;
                    try
                    {
                        resolvedType = Type.GetType(entry.type);
                    }
                    catch (Exception)
                    {
                        resolvedType = null;
                    }

                    if (resolvedType == null)
                    {
                        Debug.LogWarning($"Could not instantiate type \"{entry.type}\" for setting key \"{entry.key}\".");
                        continue;
                    }

                    if (!m_Dictionary.TryGetValue(resolvedType, out entries))
                    {
                        entries = new Dictionary<string, string>();
                        m_Dictionary[resolvedType] = entries;
                    }

                    lastTypeName = entry.type;
                    lastEntries = entries;
                }

                entries[entry.key] = entry.value;
            }

            m_DictionaryValues.Clear();
        }
    }
}
