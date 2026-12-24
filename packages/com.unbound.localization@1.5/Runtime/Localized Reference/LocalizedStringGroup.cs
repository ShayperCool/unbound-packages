// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using Unity.Properties;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;

namespace UnityEngine.Localization
{
    [Serializable]
    [UxmlObject]
    public partial class LocalizedStringGroup : CustomBinding, ILocalizedStringList
    {
        [SerializeField]
        private List<LocalizedString> m_Strings = new List<LocalizedString>();

        [NonSerialized]
        private LocalizedListChangeHandler m_ListChangeHandler;

        [NonSerialized]
        private bool m_Subscribed;

        public List<LocalizedString> Strings
        {
            get
            {
                if (m_Strings == null)
                    m_Strings = new List<LocalizedString>();
                return m_Strings;
            }
            set
            {
                m_Strings = value ?? new List<LocalizedString>();
                MarkDirty();
            }
        }

        public event LocalizedListChangeHandler ListChanged
        {
            add
            {
                if (value == null)
                    return;
                m_ListChangeHandler += value;
                if (!m_Subscribed)
                {
                    m_Subscribed = true;
                    LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
                }
                value.Invoke(GetLocalizedList());
            }
            remove
            {
                if (value == null)
                    return;
                m_ListChangeHandler -= value;
                if (m_ListChangeHandler == null && m_Subscribed)
                {
                    m_Subscribed = false;
                    LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
                }
            }
        }

        public LocalizedStringGroup()
        {
            updateTrigger = BindingUpdateTrigger.WhenDirty;
        }

        private void OnLocaleChanged(Locale locale)
        {
            MarkDirty();
            m_ListChangeHandler?.Invoke(GetLocalizedList());
        }

        public List<string> GetLocalizedList(List<string> target = null)
        {
            if (target == null)
                target = new List<string>(m_Strings != null ? m_Strings.Count : 0);
            else
                target.Clear();

            if (m_Strings == null)
                return target;

            for (int i = 0; i < m_Strings.Count; i++)
            {
                var ls = m_Strings[i];
                target.Add(ls != null && !ls.IsEmpty ? ls.GetLocalizedString() : string.Empty);
            }
            return target;
        }

        public AsyncOperationHandle<List<string>> GetLocalizedListAsync(List<string> target = null)
        {
            return Addressables.ResourceManager.CreateCompletedOperation(GetLocalizedList(target), null);
        }

        protected override void OnActivated(in BindingActivationContext context)
        {
            base.OnActivated(context);
            if (!m_Subscribed)
            {
                m_Subscribed = true;
                LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            }
            MarkDirty();
        }

        protected override void OnDeactivated(in BindingActivationContext context)
        {
            if (m_ListChangeHandler == null && m_Subscribed)
            {
                m_Subscribed = false;
                LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
            }
            base.OnDeactivated(context);
        }

        protected override BindingResult Update(in BindingContext context)
        {
            var target = context.targetElement;
            if (target == null)
                return new BindingResult(BindingStatus.Success);
            var list = GetLocalizedList();
            if (ConverterGroups.TrySetValueGlobal(ref target, (PropertyPath)context.bindingId, list, out var returnCode))
                return new BindingResult(BindingStatus.Success);
            return new BindingResult(BindingStatus.Failure,
                $"Could not set LocalizedStringGroup value on '{target.GetType().Name}' at '{context.bindingId}' ({returnCode}).");
        }
    }
}
