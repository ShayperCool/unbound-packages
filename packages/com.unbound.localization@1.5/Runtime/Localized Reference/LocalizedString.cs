// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Properties;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.SmartFormat.Core.Extensions;
using UnityEngine.Localization.SmartFormat.Core.Formatting;
using UnityEngine.Localization.SmartFormat.Core.Parsing;
using UnityEngine.Localization.SmartFormat.PersistentVariables;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;

namespace UnityEngine.Localization
{
    [Serializable]
    [UxmlObject]
    public partial class LocalizedString : LocalizedReference,
        IDictionary<string, IVariable>,
        IDisposable,
        IVariableGroup,
        IVariableValueChanged,
        ISerializationCallbackReceiver
    {
        public delegate void ChangeHandler(string value);

        // Exact private serialized field name preserved for reflection compatibility (usage-report.json)
        [SerializeField]
        private List<VariableNameValuePair> m_LocalVariables = new List<VariableNameValuePair>();

        [NonSerialized]
        private Dictionary<string, IVariable> m_LocalVariablesLookup;

        [NonSerialized]
        private IList<object> m_Arguments;

        [NonSerialized]
        private ChangeHandler m_ChangeHandler;

        [NonSerialized]
        private bool m_RegisteredToLocaleChanges;

        [NonSerialized]
        private AsyncOperationHandle<LocalizedDatabase<StringTable, StringTableEntry>.TableEntryResult> m_CurrentHandle;

        [NonSerialized]
        private int m_LoadGeneration;

        [NonSerialized]
        private AsyncOperationHandle<string> m_PendingBindingHandle;

        [NonSerialized]
        private int m_BindingGeneration;

        [NonSerialized]
        private object[] m_BindingDataSourceArgs;

        public event Action<IVariable> ValueChanged;

        public event ChangeHandler StringChanged
        {
            add
            {
                if (value == null)
                    return;
                bool hadHandler = m_ChangeHandler != null;
                m_ChangeHandler += value;
                EnsureSubscribed();
                if (!IsEmpty)
                {
                    if (!hadHandler)
                    {
                        RefreshString();
                    }
                    else if (!m_CurrentHandle.IsValid() || m_CurrentHandle.IsDone)
                    {
                        StartCatchUpLoad(value);
                    }
                }
            }
            remove
            {
                if (value == null)
                    return;
                m_ChangeHandler -= value;
                if (m_ChangeHandler == null)
                    Cleanup();
            }
        }

        public IList<object> Arguments
        {
            get => m_Arguments;
            set
            {
                m_Arguments = value;
                InvalidateBindingState();
            }
        }

        public bool HasChangeHandler => m_ChangeHandler != null;

        public AsyncOperationHandle<LocalizedDatabase<StringTable, StringTableEntry>.TableEntryResult>? CurrentLoadingOperation =>
            m_CurrentHandle.IsValid() ? m_CurrentHandle : (AsyncOperationHandle<LocalizedDatabase<StringTable, StringTableEntry>.TableEntryResult>?)null;

        public AsyncOperationHandle<LocalizedDatabase<StringTable, StringTableEntry>.TableEntryResult> CurrentLoadingOperationHandle => m_CurrentHandle;

        public LocalizedString() { }

        public LocalizedString(TableReference tableReference, TableEntryReference entryReference)
        {
            SetReference(tableReference, entryReference);
        }

        private Dictionary<string, IVariable> EnsureLookup()
        {
            if (m_LocalVariablesLookup == null)
            {
                int cap = m_LocalVariables != null ? m_LocalVariables.Count : 0;
                m_LocalVariablesLookup = new Dictionary<string, IVariable>(cap, StringComparer.Ordinal);
                if (m_LocalVariables != null)
                {
                    for (int i = 0; i < m_LocalVariables.Count; i++)
                    {
                        var pair = m_LocalVariables[i];
                        if (pair != null && !string.IsNullOrEmpty(pair.name))
                            m_LocalVariablesLookup[pair.name] = pair.variable;
                    }
                }
            }
            return m_LocalVariablesLookup;
        }

        private void EnsureSubscribed()
        {
            if (!m_RegisteredToLocaleChanges)
            {
                m_RegisteredToLocaleChanges = true;
                LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
                SubscribeAllLocalVariables();
            }
        }

        private void SubscribeAllLocalVariables()
        {
            var lookup = EnsureLookup();
            foreach (var kv in lookup)
            {
                if (kv.Value is IVariableValueChanged vc)
                {
                    vc.ValueChanged -= OnLocalVariableChanged;
                    vc.ValueChanged += OnLocalVariableChanged;
                }
            }
        }

        private void UnsubscribeAllLocalVariables()
        {
            if (m_LocalVariablesLookup != null)
            {
                foreach (var kv in m_LocalVariablesLookup)
                {
                    if (kv.Value is IVariableValueChanged vc)
                        vc.ValueChanged -= OnLocalVariableChanged;
                }
            }
            if (m_LocalVariables != null)
            {
                for (int i = 0; i < m_LocalVariables.Count; i++)
                {
                    if (m_LocalVariables[i]?.variable is IVariableValueChanged vc)
                        vc.ValueChanged -= OnLocalVariableChanged;
                }
            }
        }

        private bool HasLocalVariables =>
            (m_LocalVariablesLookup != null && m_LocalVariablesLookup.Count > 0) ||
            (m_LocalVariables != null && m_LocalVariables.Count > 0);

        private void InvalidateLoadState()
        {
            m_LoadGeneration++;
            m_CurrentHandle = default;
        }

        private void InvalidateBindingState()
        {
            m_BindingGeneration++;
            m_PendingBindingHandle = default;
            MarkDirty();
        }

        private void OnSelectedLocaleChanged(Locale locale)
        {
            if (LocaleOverride != null)
                return;
            InvalidateLoadState();
            InvalidateBindingState();
            if (!IsEmpty && m_ChangeHandler != null)
                RefreshString();
        }

        private void OnLocalVariableChanged(IVariable variable)
        {
            ValueChanged?.Invoke(variable);
            InvalidateLoadState();
            InvalidateBindingState();
            if (!IsEmpty && m_ChangeHandler != null)
                RefreshString();
        }

        public void RegisterChangeHandler(ChangeHandler handler)
        {
            StringChanged += handler;
        }

        public void ClearChangeHandler()
        {
            m_ChangeHandler = null;
            Cleanup();
        }

        protected override void Initialize()
        {
            EnsureSubscribed();
        }

        protected override void Reset()
        {
            Cleanup();
        }

        protected override void Cleanup()
        {
            if (m_ChangeHandler != null || HasActiveBindings)
                return;
            if (m_RegisteredToLocaleChanges)
            {
                m_RegisteredToLocaleChanges = false;
                LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
                UnsubscribeAllLocalVariables();
            }
            InvalidateLoadState();
            m_PendingBindingHandle = default;
            m_BindingGeneration++;
        }

        protected internal override void ForceUpdate()
        {
            InvalidateLoadState();
            InvalidateBindingState();
            if (!IsEmpty && m_ChangeHandler != null)
                RefreshString();
        }

        public bool RefreshString()
        {
            if (IsEmpty)
                return false;
            if (m_CurrentHandle.IsValid() && !m_CurrentHandle.IsDone)
                return false;
            InvalidateBindingState();
            if (m_ChangeHandler == null)
                return HasActiveBindings;
            StartFullLoad();
            return true;
        }

        private static bool IsHandlerSubscribed(ChangeHandler multicast, ChangeHandler target)
        {
            if (multicast == null || target == null)
                return false;
            if (ReferenceEquals(multicast, target) || multicast.Equals(target))
                return true;
            var list = multicast.GetInvocationList();
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i].Equals(target))
                    return true;
            }
            return false;
        }

        private void StartFullLoad()
        {
            var db = LocalizationSettings.StringDatabase;
            if (db == null)
                return;

            int generation = ++m_LoadGeneration;
            var entryOp = db.GetTableEntryAsync(TableReference, TableEntryReference, LocaleOverride, FallbackState);
            if (!entryOp.IsDone && WaitForCompletion)
                entryOp.WaitForCompletion();

            // Guard against re-entrant invalidation (e.g., SelectedLocaleChanged fired during synchronous init)
            if (generation != m_LoadGeneration)
                return;

            m_CurrentHandle = entryOp;
            if (entryOp.IsDone)
            {
                DeliverTableEntryResult(db, entryOp.Result, m_ChangeHandler);
                return;
            }

            entryOp.Completed += op =>
            {
                if (generation != m_LoadGeneration)
                    return;
                var target = m_ChangeHandler;
                if (target == null)
                    return;
                DeliverTableEntryResult(db, op.Result, target);
            };
        }

        private void StartCatchUpLoad(ChangeHandler singleHandler)
        {
            var db = LocalizationSettings.StringDatabase;
            if (db == null || singleHandler == null)
                return;

            int generation = m_LoadGeneration;
            var entryOp = db.GetTableEntryAsync(TableReference, TableEntryReference, LocaleOverride, FallbackState);
            if (!entryOp.IsDone && WaitForCompletion)
                entryOp.WaitForCompletion();

            if (generation != m_LoadGeneration || !IsHandlerSubscribed(m_ChangeHandler, singleHandler))
                return;

            if (entryOp.IsDone)
            {
                DeliverTableEntryResult(db, entryOp.Result, singleHandler);
                return;
            }

            entryOp.Completed += op =>
            {
                if (generation != m_LoadGeneration || !IsHandlerSubscribed(m_ChangeHandler, singleHandler))
                    return;
                DeliverTableEntryResult(db, op.Result, singleHandler);
            };
        }

        private void DeliverTableEntryResult(
            LocalizedStringDatabase db,
            LocalizedDatabase<StringTable, StringTableEntry>.TableEntryResult result,
            ChangeHandler handler)
        {
            if (handler == null || db == null)
                return;

            var effectiveTable = TableReference.ReferenceType == TableReference.Type.Empty ? db.DefaultTable : TableReference;
            var effectiveLocale = LocaleOverride ?? LocalizationSettings.SelectedLocale;
            if (effectiveLocale == null && result.Table != null)
                effectiveLocale = LocalizationSettings.AvailableLocales?.GetLocale(result.Table.LocaleIdentifier);

            IVariableGroup locals = HasLocalVariables ? this : null;
            string localized;
            try
            {
                localized = db.FormatEntry(
                    result.Table,
                    result.Entry,
                    effectiveTable,
                    TableEntryReference,
                    effectiveLocale,
                    m_Arguments,
                    locals);
            }
            catch (FormattingException ex)
            {
                Debug.LogException(ex);
                return;
            }
            catch (ParsingErrors ex)
            {
                Debug.LogException(ex);
                return;
            }

            handler.Invoke(localized);
        }

        public string GetLocalizedString()
        {
            return GetLocalizedString(m_Arguments);
        }

        public string GetLocalizedString(IList<object> arguments)
        {
            var db = LocalizationSettings.StringDatabase;
            IVariableGroup locals = HasLocalVariables ? this : null;
            return db.GetLocalizedStringInternal(TableReference, TableEntryReference, arguments ?? m_Arguments, LocaleOverride, FallbackState, locals);
        }

        public string GetLocalizedString(params object[] arguments)
        {
            return GetLocalizedString((IList<object>)arguments);
        }

        public AsyncOperationHandle<string> GetLocalizedStringAsync()
        {
            return GetLocalizedStringAsync(m_Arguments);
        }

        public AsyncOperationHandle<string> GetLocalizedStringAsync(IList<object> arguments)
        {
            var db = LocalizationSettings.StringDatabase;
            IVariableGroup locals = HasLocalVariables ? this : null;
            return db.GetLocalizedStringAsync(TableReference, TableEntryReference, arguments ?? m_Arguments, LocaleOverride, FallbackState, locals);
        }

        public AsyncOperationHandle<string> GetLocalizedStringAsync(params object[] arguments)
        {
            return GetLocalizedStringAsync((IList<object>)arguments);
        }

        public object GetSourceValue(ISelectorInfo selector) => GetLocalizedString();

        // IDictionary<string, IVariable> & IVariableGroup
        public int Count => EnsureLookup().Count;
        public bool IsReadOnly => false;
        public ICollection<string> Keys => EnsureLookup().Keys;
        public ICollection<IVariable> Values => EnsureLookup().Values;

        public IVariable this[string name]
        {
            get => EnsureLookup()[name];
            set
            {
                var lookup = EnsureLookup();
                if (lookup.TryGetValue(name, out var prev) && prev is IVariableValueChanged prevVc)
                    prevVc.ValueChanged -= OnLocalVariableChanged;
                lookup[name] = value;
                SyncListEntry(name, value);
                if (m_RegisteredToLocaleChanges && value is IVariableValueChanged vc)
                    vc.ValueChanged += OnLocalVariableChanged;
                InvalidateBindingState();
            }
        }

        private void SyncListEntry(string name, IVariable value)
        {
            if (m_LocalVariables == null)
                m_LocalVariables = new List<VariableNameValuePair>();
            for (int i = 0; i < m_LocalVariables.Count; i++)
            {
                if (m_LocalVariables[i] != null && m_LocalVariables[i].name == name)
                {
                    m_LocalVariables[i].variable = value;
                    return;
                }
            }
            m_LocalVariables.Add(new VariableNameValuePair { name = name, variable = value });
        }

        public void Add(string name, IVariable variable)
        {
            var lookup = EnsureLookup();
            lookup.Add(name, variable);
            SyncListEntry(name, variable);
            if (m_RegisteredToLocaleChanges && variable is IVariableValueChanged vc)
                vc.ValueChanged += OnLocalVariableChanged;
            InvalidateBindingState();
        }

        public void Add(KeyValuePair<string, IVariable> item) => Add(item.Key, item.Value);

        public bool ContainsKey(string name) => EnsureLookup().ContainsKey(name);

        public bool Contains(KeyValuePair<string, IVariable> item) =>
            ((ICollection<KeyValuePair<string, IVariable>>)EnsureLookup()).Contains(item);

        public bool TryGetValue(string name, out IVariable value) => EnsureLookup().TryGetValue(name, out value);

        public bool Remove(string name)
        {
            var lookup = EnsureLookup();
            if (!lookup.TryGetValue(name, out var prev))
                return false;
            if (prev is IVariableValueChanged vc)
                vc.ValueChanged -= OnLocalVariableChanged;
            lookup.Remove(name);
            if (m_LocalVariables != null)
            {
                for (int i = m_LocalVariables.Count - 1; i >= 0; i--)
                {
                    if (m_LocalVariables[i] != null && m_LocalVariables[i].name == name)
                        m_LocalVariables.RemoveAt(i);
                }
            }
            InvalidateBindingState();
            return true;
        }

        public bool Remove(KeyValuePair<string, IVariable> item) => Contains(item) && Remove(item.Key);

        public void Clear()
        {
            UnsubscribeAllLocalVariables();
            m_LocalVariablesLookup?.Clear();
            m_LocalVariables?.Clear();
            InvalidateBindingState();
        }

        public void CopyTo(KeyValuePair<string, IVariable>[] array, int arrayIndex)
        {
            ((ICollection<KeyValuePair<string, IVariable>>)EnsureLookup()).CopyTo(array, arrayIndex);
        }

        public IEnumerator GetEnumerator() => EnsureLookup().GetEnumerator();

        IEnumerator<KeyValuePair<string, IVariable>> IEnumerable<KeyValuePair<string, IVariable>>.GetEnumerator() =>
            EnsureLookup().GetEnumerator();

        public override void OnAfterDeserialize()
        {
            base.OnAfterDeserialize();
            m_LocalVariablesLookup = null;
            EnsureLookup();
        }

        protected override BindingResult Update(in BindingContext context)
        {
            var target = context.targetElement;
            if (target == null)
                return new BindingResult(BindingStatus.Success);

            var db = LocalizationSettings.StringDatabase;
            bool hasTable = TableReference.ReferenceType != TableReference.Type.Empty ||
                            (db != null && db.DefaultTable.ReferenceType != TableReference.Type.Empty);
            if (!hasTable || TableEntryReference.ReferenceType == TableEntryReference.Type.Empty)
                return new BindingResult(BindingStatus.Success);

            if (m_PendingBindingHandle.IsValid())
            {
                if (!m_PendingBindingHandle.IsDone)
                    return new BindingResult(BindingStatus.Pending);
                string completed = m_PendingBindingHandle.Result;
                m_PendingBindingHandle = default;
                return ApplyBindingString(target, context.bindingId, completed);
            }

            IList<object> args = m_Arguments;
            if (args == null && context.dataSource != null)
            {
                if (m_BindingDataSourceArgs == null)
                    m_BindingDataSourceArgs = new object[1];
                m_BindingDataSourceArgs[0] = context.dataSource;
                args = m_BindingDataSourceArgs;
            }

            var op = GetLocalizedStringAsync(args);
            if (op.IsDone)
                return ApplyBindingString(target, context.bindingId, op.Result);

            if (WaitForCompletion)
                return ApplyBindingString(target, context.bindingId, op.WaitForCompletion());

            int gen = m_BindingGeneration;
            m_PendingBindingHandle = op;
            op.Completed += _ =>
            {
                if (gen == m_BindingGeneration)
                    MarkDirty();
            };
            return new BindingResult(BindingStatus.Pending);
        }

        private static BindingResult ApplyBindingString(VisualElement target, in BindingId bindingId, string value)
        {
            if (ConverterGroups.TrySetValueGlobal(ref target, (PropertyPath)bindingId, value ?? string.Empty, out var returnCode))
                return new BindingResult(BindingStatus.Success);
            return new BindingResult(BindingStatus.Failure,
                $"Could not set LocalizedString value on '{target?.GetType().Name}' at '{bindingId}' ({returnCode}).");
        }

        void IDisposable.Dispose()
        {
            ClearChangeHandler();
            ValueChanged = null;
            UnsubscribeAllLocalVariables();
        }
    }
}
