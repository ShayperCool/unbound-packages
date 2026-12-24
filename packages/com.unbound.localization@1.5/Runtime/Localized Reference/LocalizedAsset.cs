// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using Unity.Properties;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;

namespace UnityEngine.Localization
{
    [Serializable]
    [UxmlObject]
    public partial class LocalizedAsset<TObject> : LocalizedAssetBase, IDisposable
        where TObject : Object
    {
        public delegate void ChangeHandler(TObject value);

        [NonSerialized]
        private ChangeHandler m_ChangeHandler;

        [NonSerialized]
        private bool m_RegisteredToLocaleChanges;

        [NonSerialized]
        private AsyncOperationHandle<TObject> m_CurrentHandle;

        [NonSerialized]
        private int m_LoadGeneration;

        [NonSerialized]
        private AsyncOperationHandle<TObject> m_PendingBindingHandle;

        [NonSerialized]
        private int m_BindingGeneration;

        public event ChangeHandler AssetChanged
        {
            add
            {
                if (value == null)
                    return;
                m_ChangeHandler += value;
                EnsureSubscribed();
                if (!IsEmpty)
                {
                    int gen = m_LoadGeneration;
                    var handle = LoadAssetAsync();
                    if (handle.IsDone)
                    {
                        if (IsHandlerSubscribed(value))
                            value.Invoke(handle.Result);
                    }
                    else
                    {
                        handle.Completed += op =>
                        {
                            if (gen == m_LoadGeneration && IsHandlerSubscribed(value))
                                value.Invoke(op.Result);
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
                    Cleanup();
            }
        }

        public bool HasChangeHandler => m_ChangeHandler != null;

        public AsyncOperationHandle<TObject>? CurrentLoadingOperation =>
            m_CurrentHandle.IsValid() ? m_CurrentHandle : (AsyncOperationHandle<TObject>?)null;

        public AsyncOperationHandle<TObject> CurrentLoadingOperationHandle => m_CurrentHandle;

        public override bool WaitForCompletion
        {
            set => base.WaitForCompletion = value;
        }

        public LocalizedAsset() { }

        private void EnsureSubscribed()
        {
            if (!m_RegisteredToLocaleChanges)
            {
                m_RegisteredToLocaleChanges = true;
                LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
            }
        }

        private void OnSelectedLocaleChanged(Locale locale)
        {
            if (LocaleOverride != null)
                return;
            m_BindingGeneration++;
            m_PendingBindingHandle = default;
            MarkDirty();
            if (!IsEmpty && m_ChangeHandler != null)
                ForceUpdate();
        }

        public void RegisterChangeHandler(ChangeHandler handler) => AssetChanged += handler;

        public void ClearChangeHandler()
        {
            m_ChangeHandler = null;
            Cleanup();
        }

        protected override void Initialize() => EnsureSubscribed();

        protected override void Reset() => Cleanup();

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

        protected override void Cleanup()
        {
            if (m_ChangeHandler != null || HasActiveBindings)
                return;
            ++m_LoadGeneration;
            ++m_BindingGeneration;
            m_PendingBindingHandle = default;
            if (m_RegisteredToLocaleChanges)
            {
                m_RegisteredToLocaleChanges = false;
                LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
            }
            m_CurrentHandle = default;
        }

        protected internal override void ForceUpdate()
        {
            ++m_BindingGeneration;
            m_PendingBindingHandle = default;
            MarkDirty();
            if (IsEmpty || m_ChangeHandler == null)
                return;
            int gen = ++m_LoadGeneration;
            var handle = LoadAssetAsync();
            if (handle.IsDone)
            {
                m_ChangeHandler?.Invoke(handle.Result);
            }
            else
            {
                handle.Completed += op =>
                {
                    if (gen == m_LoadGeneration)
                        m_ChangeHandler?.Invoke(op.Result);
                };
            }
        }

        public TObject LoadAsset()
        {
            var handle = LoadAssetAsync();
            return handle.IsDone ? handle.Result : handle.WaitForCompletion();
        }

        public AsyncOperationHandle<TObject> LoadAssetAsync()
        {
            m_CurrentHandle = LocalizationSettings.AssetDatabase.GetLocalizedAssetAsync<TObject>(
                TableReference, TableEntryReference, LocaleOverride, FallbackState);
            return m_CurrentHandle;
        }

        public override AsyncOperationHandle<T> LoadAssetAsync<T>()
        {
            return LocalizationSettings.AssetDatabase.GetLocalizedAssetAsync<T>(
                TableReference, TableEntryReference, LocaleOverride, FallbackState);
        }

        public override AsyncOperationHandle<Object> LoadAssetAsObjectAsync()
        {
            return LoadAssetAsync<Object>();
        }

        protected virtual BindingResult ApplyDataBindingValue(in BindingContext context, TObject value)
        {
            var target = context.targetElement;
            if (target == null)
                return new BindingResult(BindingStatus.Success);
            if (ConverterGroups.TrySetValueGlobal(ref target, (PropertyPath)context.bindingId, value, out var returnCode))
                return new BindingResult(BindingStatus.Success);
            return new BindingResult(BindingStatus.Failure,
                $"Could not set LocalizedAsset value on '{target.GetType().Name}' at '{context.bindingId}' ({returnCode}).");
        }

        protected override BindingResult Update(in BindingContext context)
        {
            if (context.targetElement == null)
                return new BindingResult(BindingStatus.Success);

            var db = LocalizationSettings.AssetDatabase;
            bool hasTable = TableReference.ReferenceType != Tables.TableReference.Type.Empty ||
                            (db != null && db.DefaultTable.ReferenceType != Tables.TableReference.Type.Empty);
            if (!hasTable || TableEntryReference.ReferenceType == Tables.TableEntryReference.Type.Empty)
                return new BindingResult(BindingStatus.Success);

            if (m_PendingBindingHandle.IsValid())
            {
                if (!m_PendingBindingHandle.IsDone)
                    return new BindingResult(BindingStatus.Pending);
                var result = m_PendingBindingHandle.Result;
                m_PendingBindingHandle = default;
                return ApplyDataBindingValue(context, result);
            }

            var op = LoadAssetAsync();
            if (op.IsDone)
                return ApplyDataBindingValue(context, op.Result);

            if (WaitForCompletion)
                return ApplyDataBindingValue(context, op.WaitForCompletion());

            int gen = m_BindingGeneration;
            m_PendingBindingHandle = op;
            op.Completed += _ =>
            {
                if (gen == m_BindingGeneration)
                    MarkDirty();
            };
            return new BindingResult(BindingStatus.Pending);
        }

        void IDisposable.Dispose()
        {
            ClearChangeHandler();
        }
    }
}
