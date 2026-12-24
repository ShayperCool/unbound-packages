// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Localization.SmartFormat.Core.Extensions;
using UnityEngine.Localization.SmartFormat.PersistentVariables;

namespace UnityEngine.Localization.SmartFormat.Extensions
{
    [Serializable]
    public partial class PersistentVariablesSource :
        IDictionary<string, VariablesGroupAsset>,
        ISerializationCallbackReceiver,
        ISource
    {
        public partial struct ScopedUpdate : IDisposable
        {
            public void Dispose()
            {
                EndUpdateScope();
            }
        }

        [Serializable]
        internal partial class NameValuePair
        {
            [SerializeField]
            public string name;

            [NonSerialized]
            public VariablesGroupAsset group;
        }

        [SerializeField]
        private List<NameValuePair> m_Groups = new List<NameValuePair>();

        [NonSerialized]
        private Dictionary<string, VariablesGroupAsset> m_GroupLookup;

        [NonSerialized]
        private static int s_UpdateDepth;

        [NonSerialized]
        private static readonly List<WeakReference<PersistentVariablesSource>> s_Instances =
            new List<WeakReference<PersistentVariablesSource>>();

        public event Action EndUpdate;

        public static bool IsUpdating => s_UpdateDepth > 0;

        public PersistentVariablesSource(SmartFormatter formatter)
        {
            m_Groups = new List<NameValuePair>();
            RegisterInstance(this);
        }

        private static void RegisterInstance(PersistentVariablesSource instance)
        {
            lock (s_Instances)
            {
                for (int i = s_Instances.Count - 1; i >= 0; i--)
                {
                    if (!s_Instances[i].TryGetTarget(out var target))
                        s_Instances.RemoveAt(i);
                    else if (ReferenceEquals(target, instance))
                        return;
                }
                s_Instances.Add(new WeakReference<PersistentVariablesSource>(instance));
            }
        }

        internal static void BeginUpdateScope() => s_UpdateDepth++;
        internal static void EndUpdateScope()
        {
            if (s_UpdateDepth <= 0)
                return;
            s_UpdateDepth--;
            if (s_UpdateDepth == 0)
            {
                List<PersistentVariablesSource> active = null;
                lock (s_Instances)
                {
                    for (int i = s_Instances.Count - 1; i >= 0; i--)
                    {
                        if (!s_Instances[i].TryGetTarget(out var target))
                        {
                            s_Instances.RemoveAt(i);
                        }
                        else
                        {
                            if (active == null) active = new List<PersistentVariablesSource>();
                            active.Add(target);
                        }
                    }
                }
                if (active != null)
                {
                    for (int i = 0; i < active.Count; i++)
                        active[i].EndUpdate?.Invoke();
                }
            }
        }

        public static void BeginUpdating() => BeginUpdateScope();

        public static void EndUpdating() => EndUpdateScope();

        public static IDisposable UpdateScope()
        {
            BeginUpdateScope();
            return new ScopedUpdate();
        }

        private Dictionary<string, VariablesGroupAsset> EnsureLookup()
        {
            if (m_GroupLookup == null)
                RebuildLookup();
            return m_GroupLookup;
        }

        private void RebuildLookup()
        {
            int cap = m_Groups != null ? m_Groups.Count : 0;
            if (m_GroupLookup == null)
                m_GroupLookup = new Dictionary<string, VariablesGroupAsset>(cap, StringComparer.Ordinal);
            else
                m_GroupLookup.Clear();
            if (m_Groups == null)
                return;
            for (int i = 0; i < m_Groups.Count; i++)
            {
                var p = m_Groups[i];
                if (p != null && !string.IsNullOrEmpty(p.name))
                    m_GroupLookup[p.name] = p.group;
            }
        }

        private void SyncList(string name, VariablesGroupAsset group)
        {
            if (m_Groups == null)
                m_Groups = new List<NameValuePair>();
            for (int i = 0; i < m_Groups.Count; i++)
            {
                if (m_Groups[i] != null && m_Groups[i].name == name)
                {
                    m_Groups[i].group = group;
                    return;
                }
            }
            m_Groups.Add(new NameValuePair { name = name, group = group });
        }

        public int Count => EnsureLookup().Count;
        public bool IsReadOnly => false;
        public ICollection<string> Keys => EnsureLookup().Keys;
        public ICollection<VariablesGroupAsset> Values => EnsureLookup().Values;

        public VariablesGroupAsset this[string name]
        {
            get => EnsureLookup()[name];
            set
            {
                EnsureLookup()[name] = value;
                SyncList(name, value);
            }
        }

        public void Add(string name, VariablesGroupAsset group)
        {
            EnsureLookup().Add(name, group);
            SyncList(name, group);
        }

        public void Add(KeyValuePair<string, VariablesGroupAsset> item) => Add(item.Key, item.Value);

        public bool ContainsKey(string name) => EnsureLookup().ContainsKey(name);
        public bool ContainsName(string name) => ContainsKey(name);

        public bool Contains(KeyValuePair<string, VariablesGroupAsset> item) =>
            ((ICollection<KeyValuePair<string, VariablesGroupAsset>>)EnsureLookup()).Contains(item);

        public bool TryGetValue(string name, out VariablesGroupAsset value) => EnsureLookup().TryGetValue(name, out value);

        public bool Remove(string name)
        {
            bool removed = EnsureLookup().Remove(name);
            if (removed && m_Groups != null)
            {
                for (int i = m_Groups.Count - 1; i >= 0; i--)
                {
                    if (m_Groups[i] != null && m_Groups[i].name == name)
                        m_Groups.RemoveAt(i);
                }
            }
            return removed;
        }

        public bool Remove(KeyValuePair<string, VariablesGroupAsset> item) => Contains(item) && Remove(item.Key);

        public void Clear()
        {
            m_GroupLookup?.Clear();
            m_Groups?.Clear();
        }

        public void CopyTo(KeyValuePair<string, VariablesGroupAsset>[] array, int arrayIndex)
        {
            ((ICollection<KeyValuePair<string, VariablesGroupAsset>>)EnsureLookup()).CopyTo(array, arrayIndex);
        }

        public IEnumerator GetEnumerator() => EnsureLookup().GetEnumerator();

        IEnumerator<KeyValuePair<string, VariablesGroupAsset>> IEnumerable<KeyValuePair<string, VariablesGroupAsset>>.GetEnumerator() =>
            EnsureLookup().GetEnumerator();

        public bool TryEvaluateSelector(ISelectorInfo selectorInfo)
        {
            string key = selectorInfo.SelectorText;
            if (string.IsNullOrEmpty(key))
                return false;

            // 1. Nested variable group on CurrentValue
            if (selectorInfo.CurrentValue is IVariableGroup currentGroup && currentGroup.TryGetValue(key, out var nestedVar))
            {
                selectorInfo.Result = nestedVar != null ? nestedVar.GetSourceValue(selectorInfo) : null;
                return true;
            }

            // 2. Local variable group (on root selector when formatting LocalizedString)
            if (selectorInfo.SelectorIndex == 0 && selectorInfo.FormatDetails?.FormatCache?.LocalVariables is IVariableGroup localGroup)
            {
                if (localGroup.TryGetValue(key, out var localVar))
                {
                    selectorInfo.Result = localVar != null ? localVar.GetSourceValue(selectorInfo) : null;
                    return true;
                }
            }

            // 3. Registered global VariablesGroupAsset by name (root selector)
            if (selectorInfo.SelectorIndex == 0 && EnsureLookup().TryGetValue(key, out var group) && group != null)
            {
                selectorInfo.Result = group;
                return true;
            }

            return false;
        }

        public void OnBeforeSerialize() { }

        public void OnAfterDeserialize()
        {
            RebuildLookup();
        }
    }
}
