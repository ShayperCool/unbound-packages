// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace UnityEditor.Recorder
{
    [Serializable]
    public abstract class InputSettingsSelector
    {
        [SerializeField]
        private string m_Selected;

        private List<FieldInfo> m_CachedInputFields;

        protected internal InputSettingsSelector()
        {
        }

        public RecorderInputSettings Selected
        {
            get
            {
                var fields = GetInputFields();
                if (fields.Count == 0)
                    return null;

                if (!string.IsNullOrEmpty(m_Selected))
                {
                    for (int i = 0; i < fields.Count; i++)
                    {
                        if (string.Equals(fields[i].Name, m_Selected, StringComparison.Ordinal))
                        {
                            var val = fields[i].GetValue(this) as RecorderInputSettings;
                            if (val != null)
                                return val;
                        }
                    }
                }

                // Default to first available input field
                m_Selected = fields[0].Name;
                return fields[0].GetValue(this) as RecorderInputSettings;
            }
            protected set
            {
                if (value == null)
                    return;

                var fields = GetInputFields();
                Type valueType = value.GetType();
                for (int i = 0; i < fields.Count; i++)
                {
                    if (fields[i].FieldType == valueType || fields[i].FieldType.IsAssignableFrom(valueType))
                    {
                        fields[i].SetValue(this, value);
                        m_Selected = fields[i].Name;
                        return;
                    }
                }

                throw new ArgumentException($"Unsupported input settings type '{valueType.FullName}' for selector '{GetType().Name}'.", nameof(value));
            }
        }

        internal string SelectedFieldName
        {
            get => m_Selected;
            set => m_Selected = value;
        }

        internal List<FieldInfo> GetInputFields()
        {
            if (m_CachedInputFields != null)
                return m_CachedInputFields;

            m_CachedInputFields = new List<FieldInfo>();
            var allFields = GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            for (int i = 0; i < allFields.Length; i++)
            {
                if (typeof(RecorderInputSettings).IsAssignableFrom(allFields[i].FieldType))
                    m_CachedInputFields.Add(allFields[i]);
            }
            return m_CachedInputFields;
        }
    }
}
