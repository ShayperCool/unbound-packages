// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.Localization.Events;

namespace UnityEngine.Localization.Components
{
    [Serializable]
    public partial class LocalizedGameObjectEvent : LocalizedAssetEvent<GameObject, LocalizedGameObject, UnityEventGameObject>
    {
        [NonSerialized]
        private GameObject m_Current;

        public LocalizedGameObjectEvent() { }

        protected override void UpdateAsset(GameObject localizedAsset)
        {
            if (m_Current != null)
            {
                if (Application.isPlaying)
                    Destroy(m_Current);
                else
                    DestroyImmediate(m_Current);
                m_Current = null;
            }

            if (localizedAsset != null)
            {
                m_Current = Instantiate(localizedAsset, transform);
            }

            base.UpdateAsset(m_Current);
        }
    }
}
