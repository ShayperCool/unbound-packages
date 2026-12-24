// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Localization.Events;

namespace UnityEngine.Localization.Components
{
    [Serializable]
    public partial class LocalizeStringEvent : LocalizedMonoBehaviour
    {
        [SerializeField]
        private LocalizedString m_StringReference = new LocalizedString();

        [SerializeField]
        private List<Object> m_FormatArguments = new List<Object>();

        [SerializeField]
        private UnityEventString m_UpdateString = new UnityEventString();

        [NonSerialized]
        private LocalizedString.ChangeHandler m_ChangeHandler;

        public LocalizedString StringReference
        {
            get
            {
                if (m_StringReference == null)
                    m_StringReference = new LocalizedString();
                return m_StringReference;
            }
            set
            {
                if (ReferenceEquals(m_StringReference, value))
                    return;

                bool wasRegistered = m_ChangeHandler != null && m_StringReference != null;
                if (wasRegistered)
                    m_StringReference.StringChanged -= m_ChangeHandler;

                m_StringReference = value ?? new LocalizedString();

                if (isActiveAndEnabled)
                    RegisterChangeHandler();
            }
        }

        public UnityEventString OnUpdateString
        {
            get
            {
                if (m_UpdateString == null)
                    m_UpdateString = new UnityEventString();
                return m_UpdateString;
            }
            set => m_UpdateString = value ?? new UnityEventString();
        }

        public LocalizeStringEvent() { }

        private void RegisterChangeHandler()
        {
            if (m_ChangeHandler == null)
                m_ChangeHandler = UpdateString;
            if (m_StringReference == null)
                m_StringReference = new LocalizedString();
            if (m_FormatArguments != null && m_FormatArguments.Count > 0 && m_StringReference.Arguments == null)
            {
                var args = new object[m_FormatArguments.Count];
                for (int i = 0; i < m_FormatArguments.Count; i++)
                    args[i] = m_FormatArguments[i];
                m_StringReference.Arguments = args;
            }
            m_StringReference.StringChanged -= m_ChangeHandler;
            m_StringReference.StringChanged += m_ChangeHandler;
        }

        private void ClearChangeHandler()
        {
            if (m_StringReference != null && m_ChangeHandler != null)
            {
                m_StringReference.StringChanged -= m_ChangeHandler;
            }
        }

        protected virtual void OnEnable()
        {
            RegisterChangeHandler();
        }

        protected virtual void OnDisable()
        {
            ClearChangeHandler();
        }

        private void OnDestroy()
        {
            ClearChangeHandler();
            m_ChangeHandler = null;
        }

        public void SetTable(string tableReference)
        {
            StringReference.TableReference = tableReference;
        }

        public void SetEntry(string entryName)
        {
            StringReference.TableEntryReference = entryName;
        }

        public void RefreshString()
        {
            if (m_StringReference != null && !m_StringReference.IsEmpty)
                m_StringReference.RefreshString();
        }

        protected virtual void UpdateString(string value)
        {
            if (this == null || !isActiveAndEnabled)
                return;
            m_UpdateString?.Invoke(value);
        }
    }
}
