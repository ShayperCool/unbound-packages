// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Localization.Components
{
    [Serializable]
    public abstract partial class LocalizedAssetBehaviour<TObject, TReference> : LocalizedMonoBehaviour
        where TObject : Object
        where TReference : LocalizedAsset<TObject>, new()
    {
        [SerializeField]
        private TReference m_AssetReference = new TReference();

        [NonSerialized]
        private LocalizedAsset<TObject>.ChangeHandler m_ChangeHandler;

        public TReference AssetReference
        {
            get
            {
                if (m_AssetReference == null)
                    m_AssetReference = new TReference();
                return m_AssetReference;
            }
            set
            {
                if (ReferenceEquals(m_AssetReference, value))
                    return;
                if (m_AssetReference != null && m_ChangeHandler != null)
                    m_AssetReference.AssetChanged -= m_ChangeHandler;
                m_AssetReference = value ?? new TReference();
                if (isActiveAndEnabled)
                    RegisterHandler();
            }
        }

        private void RegisterHandler()
        {
            if (m_ChangeHandler == null)
                m_ChangeHandler = OnAssetChanged;
            var r = AssetReference;
            r.AssetChanged -= m_ChangeHandler;
            r.AssetChanged += m_ChangeHandler;
        }

        private void OnAssetChanged(TObject value)
        {
            if (this != null && isActiveAndEnabled)
                UpdateAsset(value);
        }

        protected virtual void OnEnable()
        {
            RegisterHandler();
        }

        protected virtual void OnDisable()
        {
            if (m_AssetReference != null && m_ChangeHandler != null)
            {
                m_AssetReference.AssetChanged -= m_ChangeHandler;
            }
        }

        protected abstract void UpdateAsset(TObject localizedAsset);
    }
}
