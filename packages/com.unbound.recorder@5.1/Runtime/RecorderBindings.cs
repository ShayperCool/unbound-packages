// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine;

namespace UnityEngine.Recorder
{
    /// <summary>
    /// Stores serialized string-to-Object scene bindings used by Editor recorders across Play Mode reloads.
    /// </summary>
    [ExecuteInEditMode]
    public class RecorderBindings : MonoBehaviour
    {
        [Serializable]
        private class PropertyObjects : SerializedDictionary<string, Object>
        {
        }

        [SerializeField]
        private PropertyObjects m_References = new PropertyObjects();

        public void SetBindingValue(string id, Object value)
        {
            if (string.IsNullOrEmpty(id))
                return;

            var dict = m_References.dictionary;
            if (dict.TryGetValue(id, out var existing) && ReferenceEquals(existing, value))
                return;

            dict[id] = value;
            MarkDirty();
        }

        public Object GetBindingValue(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;

            return m_References.dictionary.TryGetValue(id, out var value) ? value : null;
        }

        public bool HasBindingValue(string id)
        {
            if (string.IsNullOrEmpty(id))
                return false;

            return m_References.dictionary.ContainsKey(id);
        }

        public void RemoveBinding(string id)
        {
            if (string.IsNullOrEmpty(id))
                return;

            if (m_References.dictionary.Remove(id))
                MarkDirty();
        }

        public bool IsEmpty()
        {
            return m_References.dictionary.Count == 0;
        }

        public void DuplicateBinding(string src, string dst)
        {
            if (string.IsNullOrEmpty(src) || string.IsNullOrEmpty(dst))
                return;

            if (m_References.dictionary.TryGetValue(src, out var value))
                SetBindingValue(dst, value);
        }

        private void MarkDirty()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }
}
