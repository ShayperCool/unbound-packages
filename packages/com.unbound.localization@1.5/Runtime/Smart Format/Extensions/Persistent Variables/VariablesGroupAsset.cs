// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Localization.SmartFormat.Core.Extensions;

namespace UnityEngine.Localization.SmartFormat.PersistentVariables
{
    [Serializable]
    public partial class VariablesGroupAsset : ScriptableObject,
        IDictionary<string, IVariable>,
        ISerializationCallbackReceiver,
        IVariable,
        IVariableGroup
    {
        [SerializeField]
        private List<VariableNameValuePair> m_Variables = new List<VariableNameValuePair>();

        [NonSerialized]
        private Dictionary<string, IVariable> m_Lookup;

        public VariablesGroupAsset() { }

        private Dictionary<string, IVariable> EnsureLookup()
        {
            if (m_Lookup == null)
                RebuildLookup();
            return m_Lookup;
        }

        private void RebuildLookup()
        {
            int cap = m_Variables != null ? m_Variables.Count : 0;
            if (m_Lookup == null)
                m_Lookup = new Dictionary<string, IVariable>(cap, StringComparer.Ordinal);
            else
                m_Lookup.Clear();
            if (m_Variables == null)
                return;
            for (int i = 0; i < m_Variables.Count; i++)
            {
                var p = m_Variables[i];
                if (p != null && !string.IsNullOrEmpty(p.name))
                    m_Lookup[p.name] = p.variable;
            }
        }

        private void SyncList(string name, IVariable value)
        {
            if (m_Variables == null)
                m_Variables = new List<VariableNameValuePair>();
            for (int i = 0; i < m_Variables.Count; i++)
            {
                if (m_Variables[i] != null && m_Variables[i].name == name)
                {
                    m_Variables[i].variable = value;
                    return;
                }
            }
            m_Variables.Add(new VariableNameValuePair { name = name, variable = value });
        }

        public int Count => EnsureLookup().Count;
        public bool IsReadOnly => false;
        public ICollection<string> Keys => EnsureLookup().Keys;
        public ICollection<IVariable> Values => EnsureLookup().Values;

        public IVariable this[string name]
        {
            get => EnsureLookup()[name];
            set
            {
                EnsureLookup()[name] = value;
                SyncList(name, value);
            }
        }

        public void Add(string name, IVariable variable)
        {
            EnsureLookup().Add(name, variable);
            SyncList(name, variable);
        }

        public void Add(KeyValuePair<string, IVariable> item) => Add(item.Key, item.Value);

        public bool ContainsKey(string name) => EnsureLookup().ContainsKey(name);
        public bool ContainsName(string name) => ContainsKey(name);

        public bool Contains(KeyValuePair<string, IVariable> item) =>
            ((ICollection<KeyValuePair<string, IVariable>>)EnsureLookup()).Contains(item);

        public bool TryGetValue(string name, out IVariable value) => EnsureLookup().TryGetValue(name, out value);

        public bool Remove(string name)
        {
            bool removed = EnsureLookup().Remove(name);
            if (removed && m_Variables != null)
            {
                for (int i = m_Variables.Count - 1; i >= 0; i--)
                {
                    if (m_Variables[i] != null && m_Variables[i].name == name)
                        m_Variables.RemoveAt(i);
                }
            }
            return removed;
        }

        public bool Remove(KeyValuePair<string, IVariable> item) => Contains(item) && Remove(item.Key);

        public void Clear()
        {
            m_Lookup?.Clear();
            m_Variables?.Clear();
        }

        public void CopyTo(KeyValuePair<string, IVariable>[] array, int arrayIndex)
        {
            ((ICollection<KeyValuePair<string, IVariable>>)EnsureLookup()).CopyTo(array, arrayIndex);
        }

        public IEnumerator GetEnumerator() => EnsureLookup().GetEnumerator();

        IEnumerator<KeyValuePair<string, IVariable>> IEnumerable<KeyValuePair<string, IVariable>>.GetEnumerator() =>
            EnsureLookup().GetEnumerator();

        public object GetSourceValue(ISelectorInfo _) => this;

        public void OnBeforeSerialize() { }

        public void OnAfterDeserialize()
        {
            RebuildLookup();
        }
    }
}
