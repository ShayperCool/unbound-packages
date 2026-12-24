// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Localization.Events;

namespace UnityEngine.Localization.Components
{
    [Serializable]
    public partial class LocalizeStringListEvent : LocalizedMonoBehaviour
    {
        [SerializeField]
        [SerializeReference]
        private ILocalizedStringList m_ListReference;

        [SerializeField]
        private UnityEventStringList m_UpdateList = new UnityEventStringList();

        [NonSerialized]
        private LocalizedListChangeHandler m_Handler;

        public ILocalizedStringList ListReference
        {
            get => m_ListReference;
            set
            {
                if (ReferenceEquals(m_ListReference, value))
                    return;
                if (m_ListReference != null && m_Handler != null)
                    m_ListReference.ListChanged -= m_Handler;
                m_ListReference = value;
                if (isActiveAndEnabled && m_ListReference != null)
                {
                    if (m_Handler == null)
                        m_Handler = OnListChanged;
                    m_ListReference.ListChanged += m_Handler;
                }
            }
        }

        public UnityEventStringList OnUpdateList
        {
            get
            {
                if (m_UpdateList == null)
                    m_UpdateList = new UnityEventStringList();
                return m_UpdateList;
            }
            set => m_UpdateList = value ?? new UnityEventStringList();
        }

        public LocalizeStringListEvent() { }

        private void OnListChanged(List<string> values)
        {
            if (this != null && isActiveAndEnabled)
                m_UpdateList?.Invoke(values);
        }

        private void OnEnable()
        {
            if (m_ListReference != null)
            {
                if (m_Handler == null)
                    m_Handler = OnListChanged;
                m_ListReference.ListChanged -= m_Handler;
                m_ListReference.ListChanged += m_Handler;
            }
        }

        private void OnDisable()
        {
            if (m_ListReference != null && m_Handler != null)
                m_ListReference.ListChanged -= m_Handler;
        }
    }
}
