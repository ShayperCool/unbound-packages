// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal class PreferenceDictionary : ScriptableObject, ISerializationCallbackReceiver, IHasDefault
    {
        private readonly Dictionary<string, bool> m_BoolMap = new Dictionary<string, bool>();
        private readonly Dictionary<string, int> m_IntMap = new Dictionary<string, int>();
        private readonly Dictionary<string, float> m_FloatMap = new Dictionary<string, float>();
        private readonly Dictionary<string, string> m_StringMap = new Dictionary<string, string>();
        private readonly Dictionary<string, Color> m_ColorMap = new Dictionary<string, Color>();

        [SerializeField]
        private List<string> m_bool_keys = new List<string>();

        [SerializeField]
        private List<string> m_int_keys = new List<string>();

        [SerializeField]
        private List<string> m_float_keys = new List<string>();

        [SerializeField]
        private List<string> m_string_keys = new List<string>();

        [SerializeField]
        private List<string> m_Color_keys = new List<string>();

        [SerializeField]
        private List<bool> m_bool_values = new List<bool>();

        [SerializeField]
        private List<int> m_int_values = new List<int>();

        [SerializeField]
        private List<float> m_float_values = new List<float>();

        [SerializeField]
        private List<string> m_string_values = new List<string>();

        [SerializeField]
        private List<Color> m_Color_values = new List<Color>();

        internal IReadOnlyDictionary<string, bool> boolValues => m_BoolMap;
        internal IReadOnlyDictionary<string, int> intValues => m_IntMap;
        internal IReadOnlyDictionary<string, float> floatValues => m_FloatMap;
        internal IReadOnlyDictionary<string, string> stringValues => m_StringMap;
        internal IReadOnlyDictionary<string, Color> colorValues => m_ColorMap;

        public void OnBeforeSerialize()
        {
            SyncToLists(m_BoolMap, ref m_bool_keys, ref m_bool_values);
            SyncToLists(m_IntMap, ref m_int_keys, ref m_int_values);
            SyncToLists(m_FloatMap, ref m_float_keys, ref m_float_values);
            SyncToLists(m_StringMap, ref m_string_keys, ref m_string_values);
            SyncToLists(m_ColorMap, ref m_Color_keys, ref m_Color_values);
        }

        public void OnAfterDeserialize()
        {
            SyncFromLists(m_bool_keys, m_bool_values, m_BoolMap);
            SyncFromLists(m_int_keys, m_int_values, m_IntMap);
            SyncFromLists(m_float_keys, m_float_values, m_FloatMap);
            SyncFromLists(m_string_keys, m_string_values, m_StringMap);
            SyncFromLists(m_Color_keys, m_Color_values, m_ColorMap);
        }

        static void SyncToLists<T>(Dictionary<string, T> dict, ref List<string> keys, ref List<T> values)
        {
            if (keys == null) keys = new List<string>();
            else keys.Clear();

            if (values == null) values = new List<T>();
            else values.Clear();

            foreach (var kv in dict)
            {
                keys.Add(kv.Key);
                values.Add(kv.Value);
            }
        }

        static void SyncFromLists<T>(List<string> keys, List<T> values, Dictionary<string, T> dict)
        {
            dict.Clear();
            if (keys == null || values == null)
                return;

            int count = Mathf.Min(keys.Count, values.Count);
            for (int i = 0; i < count; i++)
            {
                string key = keys[i];
                if (!string.IsNullOrEmpty(key))
                    dict[key] = values[i];
            }
        }

        public void SetDefaultValues()
        {
            Clear();
        }

        internal void Clear()
        {
            m_BoolMap.Clear();
            m_IntMap.Clear();
            m_FloatMap.Clear();
            m_StringMap.Clear();
            m_ColorMap.Clear();
            EditorUtility.SetDirty(this);
        }

        internal bool HasKey(string key)
        {
            return m_BoolMap.ContainsKey(key) ||
                   m_IntMap.ContainsKey(key) ||
                   m_FloatMap.ContainsKey(key) ||
                   m_StringMap.ContainsKey(key) ||
                   m_ColorMap.ContainsKey(key);
        }

        internal void DeleteKey(string key)
        {
            m_BoolMap.Remove(key);
            m_IntMap.Remove(key);
            m_FloatMap.Remove(key);
            m_StringMap.Remove(key);
            m_ColorMap.Remove(key);
            EditorUtility.SetDirty(this);
        }

        internal bool GetBool(string key, bool fallback = false) =>
            m_BoolMap.TryGetValue(key, out bool v) ? v : fallback;

        internal void SetBool(string key, bool value)
        {
            m_BoolMap[key] = value;
            EditorUtility.SetDirty(this);
        }

        internal int GetInt(string key, int fallback = 0) =>
            m_IntMap.TryGetValue(key, out int v) ? v : fallback;

        internal void SetInt(string key, int value)
        {
            m_IntMap[key] = value;
            EditorUtility.SetDirty(this);
        }

        internal float GetFloat(string key, float fallback = 0f) =>
            m_FloatMap.TryGetValue(key, out float v) ? v : fallback;

        internal void SetFloat(string key, float value)
        {
            m_FloatMap[key] = value;
            EditorUtility.SetDirty(this);
        }

        internal string GetString(string key, string fallback = "") =>
            m_StringMap.TryGetValue(key, out string v) ? v : fallback;

        internal void SetString(string key, string value)
        {
            m_StringMap[key] = value ?? string.Empty;
            EditorUtility.SetDirty(this);
        }

        internal Color GetColor(string key, Color fallback) =>
            m_ColorMap.TryGetValue(key, out Color v) ? v : fallback;

        internal void SetColor(string key, Color value)
        {
            m_ColorMap[key] = value;
            EditorUtility.SetDirty(this);
        }
    }
}
