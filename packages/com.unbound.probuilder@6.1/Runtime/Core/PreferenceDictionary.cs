using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder
{
    internal sealed class PreferenceDictionary : ScriptableObject, ISerializationCallbackReceiver
    {
        private readonly Dictionary<string, bool> m_Bool = new Dictionary<string, bool>();
        private readonly Dictionary<string, int> m_Int = new Dictionary<string, int>();
        private readonly Dictionary<string, float> m_Float = new Dictionary<string, float>();
        private readonly Dictionary<string, string> m_String = new Dictionary<string, string>();
        private readonly Dictionary<string, Color> m_Color = new Dictionary<string, Color>();
        private readonly Dictionary<string, Material> m_Material = new Dictionary<string, Material>();

        [SerializeField] private List<string> m_Bool_keys = new List<string>();
        [SerializeField] private List<string> m_Int_keys = new List<string>();
        [SerializeField] private List<string> m_Float_keys = new List<string>();
        [SerializeField] private List<string> m_String_keys = new List<string>();
        [SerializeField] private List<string> m_Color_keys = new List<string>();
        [SerializeField] private List<string> m_Material_keys = new List<string>();

        [SerializeField] private List<bool> m_Bool_values = new List<bool>();
        [SerializeField] private List<int> m_Int_values = new List<int>();
        [SerializeField] private List<float> m_Float_values = new List<float>();
        [SerializeField] private List<string> m_String_values = new List<string>();
        [SerializeField] private List<Color> m_Color_values = new List<Color>();
        [SerializeField] private List<Material> m_Material_values = new List<Material>();

        public void OnBeforeSerialize()
        {
            SerializeDict(m_Bool, m_Bool_keys, m_Bool_values);
            SerializeDict(m_Int, m_Int_keys, m_Int_values);
            SerializeDict(m_Float, m_Float_keys, m_Float_values);
            SerializeDict(m_String, m_String_keys, m_String_values);
            SerializeDict(m_Color, m_Color_keys, m_Color_values);
            SerializeDict(m_Material, m_Material_keys, m_Material_values);
        }

        public void OnAfterDeserialize()
        {
            DeserializeDict(m_Bool_keys, m_Bool_values, m_Bool);
            DeserializeDict(m_Int_keys, m_Int_values, m_Int);
            DeserializeDict(m_Float_keys, m_Float_values, m_Float);
            DeserializeDict(m_String_keys, m_String_values, m_String);
            DeserializeDict(m_Color_keys, m_Color_values, m_Color);
            DeserializeDict(m_Material_keys, m_Material_values, m_Material);
        }

        private static void SerializeDict<T>(Dictionary<string, T> dict, List<string> keys, List<T> values)
        {
            keys.Clear();
            values.Clear();
            foreach (var kv in dict)
            {
                keys.Add(kv.Key);
                values.Add(kv.Value);
            }
        }

        private static void DeserializeDict<T>(List<string> keys, List<T> values, Dictionary<string, T> dict)
        {
            dict.Clear();
            if (keys == null || values == null) return;
            int n = System.Math.Min(keys.Count, values.Count);
            for (int i = 0; i < n; i++)
            {
                if (keys[i] != null)
                    dict[keys[i]] = values[i];
            }
        }

        public bool HasKey(string key) =>
            m_Bool.ContainsKey(key) || m_Int.ContainsKey(key) || m_Float.ContainsKey(key) ||
            m_String.ContainsKey(key) || m_Color.ContainsKey(key) || m_Material.ContainsKey(key);

        public void DeleteKey(string key)
        {
            m_Bool.Remove(key);
            m_Int.Remove(key);
            m_Float.Remove(key);
            m_String.Remove(key);
            m_Color.Remove(key);
            m_Material.Remove(key);
        }

        public bool GetBool(string key, bool fallback = false) => m_Bool.TryGetValue(key, out var v) ? v : fallback;
        public int GetInt(string key, int fallback = 0) => m_Int.TryGetValue(key, out var v) ? v : fallback;
        public float GetFloat(string key, float fallback = 0f) => m_Float.TryGetValue(key, out var v) ? v : fallback;
        public string GetString(string key, string fallback = null) => m_String.TryGetValue(key, out var v) ? v : fallback;
        public Color GetColor(string key, Color fallback = default) => m_Color.TryGetValue(key, out var v) ? v : fallback;
        public Material GetMaterial(string key, Material fallback = null) => m_Material.TryGetValue(key, out var v) ? v : fallback;

        public void SetBool(string key, bool value) => m_Bool[key] = value;
        public void SetInt(string key, int value) => m_Int[key] = value;
        public void SetFloat(string key, float value) => m_Float[key] = value;
        public void SetString(string key, string value) => m_String[key] = value;
        public void SetColor(string key, Color value) => m_Color[key] = value;
        public void SetMaterial(string key, Material value) => m_Material[key] = value;

        public void Clear()
        {
            m_Bool.Clear(); m_Int.Clear(); m_Float.Clear();
            m_String.Clear(); m_Color.Clear(); m_Material.Clear();
        }
    }
}
