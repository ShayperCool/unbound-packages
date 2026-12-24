// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.Events;

namespace UnityEngine.Localization.Components
{
    [Serializable]
    public partial class LocalizedAssetEvent<TObject, TReference, TEvent> : LocalizedAssetBehaviour<TObject, TReference>
        where TObject : Object
        where TReference : LocalizedAsset<TObject>, new()
        where TEvent : UnityEvent<TObject>, new()
    {
        [SerializeField]
        private TEvent m_UpdateAsset = new TEvent();

        public TEvent OnUpdateAsset
        {
            get
            {
                if (m_UpdateAsset == null)
                    m_UpdateAsset = new TEvent();
                return m_UpdateAsset;
            }
            set => m_UpdateAsset = value ?? new TEvent();
        }

        public LocalizedAssetEvent() { }

        protected override void UpdateAsset(TObject localizedAsset)
        {
            m_UpdateAsset?.Invoke(localizedAsset);
        }
    }
}
