// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace UnityEngine.Localization
{
    [Serializable]
    public abstract partial class LocalizedTable<TTable, TEntry> : ISerializationCallbackReceiver
        where TTable : DetailedLocalizationTable<TEntry>
        where TEntry : TableEntry
    {
        public delegate void ChangeHandler(TTable value);

        [NonSerialized]
        protected TableReference m_CurrentTable;

        [SerializeField]
        private TableReference m_TableReference;

        [NonSerialized]
        private ChangeHandler m_ChangeHandler;

        [NonSerialized]
        private bool m_Subscribed;

        [NonSerialized]
        private AsyncOperationHandle<TTable> m_CurrentHandle;

        [NonSerialized]
        private int m_LoadGeneration;

        protected abstract LocalizedDatabase<TTable, TEntry> Database { get; }

        public TableReference TableReference
        {
            get => m_TableReference;
            set
            {
                if (!m_TableReference.Equals(value))
                {
                    m_TableReference = value;
                    m_CurrentTable = value;
                    ForceUpdate();
                }
            }
        }

        public bool IsEmpty => m_TableReference.ReferenceType == TableReference.Type.Empty;

        public AsyncOperationHandle<TTable>? CurrentLoadingOperation =>
            m_CurrentHandle.IsValid() ? m_CurrentHandle : (AsyncOperationHandle<TTable>?)null;

        public AsyncOperationHandle<TTable> CurrentLoadingOperationHandle => m_CurrentHandle;

        public event ChangeHandler TableChanged
        {
            add
            {
                if (value == null)
                    return;
                m_ChangeHandler += value;
                if (!m_Subscribed)
                {
                    m_Subscribed = true;
                    LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
                }
                if (!IsEmpty)
                {
                    int gen = m_LoadGeneration;
                    var op = GetTableAsync();
                    if (op.IsDone)
                    {
                        if (IsHandlerSubscribed(value))
                            value.Invoke(op.Result);
                    }
                    else
                    {
                        op.Completed += h =>
                        {
                            if (gen == m_LoadGeneration && IsHandlerSubscribed(value))
                                value.Invoke(h.Result);
                        };
                    }
                }
            }
            remove
            {
                if (value == null)
                    return;
                m_ChangeHandler -= value;
                if (m_ChangeHandler == null)
                {
                    ++m_LoadGeneration;
                    if (m_Subscribed)
                    {
                        m_Subscribed = false;
                        LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
                    }
                }
            }
        }

        private bool IsHandlerSubscribed(ChangeHandler handler)
        {
            var current = m_ChangeHandler;
            if (current == null || handler == null)
                return false;
            if (ReferenceEquals(current, handler))
                return true;
            var list = current.GetInvocationList();
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i].Equals(handler))
                    return true;
            }
            return false;
        }

        public LocalizedTable() { }

        private void OnSelectedLocaleChanged(Locale locale)
        {
            if (!IsEmpty && m_ChangeHandler != null)
                ForceUpdate();
        }

        protected void ForceUpdate()
        {
            if (IsEmpty || m_ChangeHandler == null)
                return;
            int gen = ++m_LoadGeneration;
            var op = GetTableAsync();
            if (op.IsDone)
            {
                m_ChangeHandler?.Invoke(op.Result);
            }
            else
            {
                op.Completed += h =>
                {
                    if (gen == m_LoadGeneration)
                        m_ChangeHandler?.Invoke(h.Result);
                };
            }
        }

        public AsyncOperationHandle<TTable> GetTableAsync()
        {
            var db = Database;
            if (db == null)
                return Addressables.ResourceManager.CreateCompletedOperation<TTable>(null, "Localization database is unavailable.");
            m_CurrentHandle = db.GetTableAsync(m_TableReference);
            return m_CurrentHandle;
        }

        public TTable GetTable()
        {
            var db = Database;
            return db != null ? db.GetTable(m_TableReference) : null;
        }

        public void OnBeforeSerialize()
        {
        }

        public void OnAfterDeserialize()
        {
            m_CurrentTable = m_TableReference;
        }

        public override string ToString() => m_TableReference.ToString();
    }
}
