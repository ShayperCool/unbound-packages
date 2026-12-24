// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using Unity.Properties;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;

namespace UnityEngine.Localization
{
    [Serializable]
    [UxmlObject]
    public partial class LocalizedStringList : LocalizedString, ILocalizedStringList
    {
        [UxmlAttribute("separator")]
        [SerializeField]
        private string m_Separator = ",";

        [NonSerialized]
        private LocalizedListChangeHandler m_ListChangeHandler;

        [NonSerialized]
        private ChangeHandler m_InternalStringHandler;

        public string Separator
        {
            get => m_Separator;
            set => m_Separator = value;
        }

        public event LocalizedListChangeHandler ListChanged
        {
            add
            {
                if (value == null)
                    return;
                m_ListChangeHandler += value;
                if (m_InternalStringHandler == null)
                {
                    m_InternalStringHandler = OnStringUpdated;
                    StringChanged += m_InternalStringHandler;
                }
                else if (!IsEmpty)
                {
                    value.Invoke(GetLocalizedList());
                }
            }
            remove
            {
                if (value == null)
                    return;
                m_ListChangeHandler -= value;
                if (m_ListChangeHandler == null && m_InternalStringHandler != null)
                {
                    StringChanged -= m_InternalStringHandler;
                    m_InternalStringHandler = null;
                }
            }
        }

        public LocalizedStringList() { }

        public LocalizedStringList(TableReference tableReference, TableEntryReference entryReference)
            : base(tableReference, entryReference) { }

        private void OnStringUpdated(string value)
        {
            if (m_ListChangeHandler == null)
                return;
            m_ListChangeHandler.Invoke(SplitString(value, null));
        }

        private List<string> SplitString(string value, List<string> target)
        {
            if (target == null)
                target = new List<string>();
            else
                target.Clear();

            if (string.IsNullOrEmpty(value))
                return target;

            string sep = string.IsNullOrEmpty(m_Separator) ? "," : m_Separator;
            int pos = 0;
            while (pos <= value.Length)
            {
                int idx = value.IndexOf(sep, pos, StringComparison.Ordinal);
                if (idx < 0)
                {
                    target.Add(value.Substring(pos));
                    break;
                }
                target.Add(value.Substring(pos, idx - pos));
                pos = idx + sep.Length;
            }
            return target;
        }

        public List<string> GetLocalizedList(List<string> target = null)
        {
            string val = GetLocalizedString();
            return SplitString(val, target);
        }

        public AsyncOperationHandle<List<string>> GetLocalizedListAsync(List<string> target = null)
        {
            var op = GetLocalizedStringAsync();
            if (op.IsDone)
                return Addressables.ResourceManager.CreateCompletedOperation(SplitString(op.Result, target), null);
            return Addressables.ResourceManager.CreateChainOperation(op, h =>
                Addressables.ResourceManager.CreateCompletedOperation(SplitString(h.Result, target), null));
        }

        protected override void Initialize()
        {
            base.Initialize();
        }

        protected override void Cleanup()
        {
            if (m_InternalStringHandler != null)
            {
                StringChanged -= m_InternalStringHandler;
                m_InternalStringHandler = null;
            }
            base.Cleanup();
        }

        protected override BindingResult Update(in BindingContext context)
        {
            var target = context.targetElement;
            if (target == null)
                return new BindingResult(BindingStatus.Success);
            if (IsEmpty)
                return new BindingResult(BindingStatus.Success);
            var list = GetLocalizedList();
            if (ConverterGroups.TrySetValueGlobal(ref target, (PropertyPath)context.bindingId, list, out var returnCode))
                return new BindingResult(BindingStatus.Success);
            return new BindingResult(BindingStatus.Failure,
                $"Could not set LocalizedStringList value on '{target.GetType().Name}' at '{context.bindingId}' ({returnCode}).");
        }
    }
}
