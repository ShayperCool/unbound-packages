// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;

namespace UnityEngine.Localization
{
    [Serializable]
    [UxmlObject]
    public abstract partial class LocalizedReference : CustomBinding, ISerializationCallbackReceiver
    {
        [UxmlAttribute("table")]
        [SerializeField]
        private TableReference m_TableReference;

        [UxmlAttribute("entry")]
        [SerializeField]
        private TableEntryReference m_TableEntryReference;

        [UxmlAttribute("fallback-state")]
        [SerializeField]
        private FallbackBehavior m_FallbackState = FallbackBehavior.UseProjectSettings;

        [UxmlAttribute("wait-for-completion")]
        [SerializeField]
        private bool m_WaitForCompletion;

        [NonSerialized]
        private Locale m_LocaleOverride;

        [NonSerialized]
        protected TableReference m_CurrentTable;

        [NonSerialized]
        protected TableEntryReference m_CurrentTableEntry;

        [NonSerialized]
        private int m_ActiveBindingCount;

        internal bool HasActiveBindings => m_ActiveBindingCount > 0;

        public TableReference TableReference
        {
            get => m_TableReference;
            set
            {
                if (!m_TableReference.Equals(value))
                {
                    m_TableReference = value;
                    MarkDirty();
                    ForceUpdate();
                }
            }
        }

        public TableEntryReference TableEntryReference
        {
            get => m_TableEntryReference;
            set
            {
                if (!m_TableEntryReference.Equals(value))
                {
                    m_TableEntryReference = value;
                    MarkDirty();
                    ForceUpdate();
                }
            }
        }

        public Locale LocaleOverride
        {
            get => m_LocaleOverride;
            set
            {
                if (!ReferenceEquals(m_LocaleOverride, value))
                {
                    m_LocaleOverride = value;
                    MarkDirty();
                    ForceUpdate();
                }
            }
        }

        public FallbackBehavior FallbackState
        {
            get => m_FallbackState;
            set
            {
                if (m_FallbackState != value)
                {
                    m_FallbackState = value;
                    MarkDirty();
                }
            }
        }

        public virtual bool WaitForCompletion
        {
            get => m_WaitForCompletion;
            set => m_WaitForCompletion = value;
        }

        public bool IsEmpty =>
            m_TableReference.ReferenceType == TableReference.Type.Empty ||
            m_TableEntryReference.ReferenceType == TableEntryReference.Type.Empty;

        public LocalizedReference()
        {
            updateTrigger = BindingUpdateTrigger.WhenDirty;
        }

        public void SetReference(TableReference table, TableEntryReference entry)
        {
            m_TableReference = table;
            m_TableEntryReference = entry;
            MarkDirty();
            ForceUpdate();
        }

        protected abstract void Initialize();
        protected abstract void Reset();
        protected abstract void Cleanup();
        protected internal abstract void ForceUpdate();

        protected override void OnActivated(in BindingActivationContext context)
        {
            base.OnActivated(context);
            m_ActiveBindingCount++;
            Initialize();
            MarkDirty();
        }

        protected override void OnDeactivated(in BindingActivationContext context)
        {
            if (m_ActiveBindingCount > 0)
                m_ActiveBindingCount--;
            if (m_ActiveBindingCount == 0)
                Cleanup();
            base.OnDeactivated(context);
        }

        public virtual void OnBeforeSerialize()
        {
        }

        public virtual void OnAfterDeserialize()
        {
            m_CurrentTable = m_TableReference;
            m_CurrentTableEntry = m_TableEntryReference;
            MarkDirty();
        }

        public override string ToString() => $"{m_TableReference}/{m_TableEntryReference}";
    }
}
