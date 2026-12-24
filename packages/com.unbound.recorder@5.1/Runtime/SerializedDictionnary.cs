// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.Recorder
{
    /// <summary>
    /// Unity-serializable dictionary backed by parallel key and value lists.
    /// </summary>
    [Serializable]
    internal class SerializedDictionary<TKey, TValue> : ISerializationCallbackReceiver
    {
        private readonly Dictionary<TKey, TValue> m_Dictionary = new Dictionary<TKey, TValue>();

        [SerializeField]
        private List<TKey> m_Keys = new List<TKey>();

        [SerializeField]
        private List<TValue> m_Values = new List<TValue>();

        public Dictionary<TKey, TValue> dictionary => m_Dictionary;

        public void OnBeforeSerialize()
        {
            m_Keys.Clear();
            m_Values.Clear();
            foreach (var kv in m_Dictionary)
            {
                m_Keys.Add(kv.Key);
                m_Values.Add(kv.Value);
            }
        }

        public void OnAfterDeserialize()
        {
            m_Dictionary.Clear();
            int count = m_Keys.Count < m_Values.Count ? m_Keys.Count : m_Values.Count;
            for (int i = 0; i < count; i++)
            {
                var key = m_Keys[i];
                if (key != null)
                    m_Dictionary[key] = m_Values[i];
            }
        }
    }
}
