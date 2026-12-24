// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.Events;

namespace UnityEngine.Localization.PropertyVariants.TrackedObjects
{
    [Serializable]
    public partial class TrackedMonoBehaviourObject : JsonSerializerTrackedObject
    {
        [SerializeField]
        private UnityEvent m_Changed = new UnityEvent();

        public UnityEvent Changed
        {
            get
            {
                if (m_Changed == null)
                    m_Changed = new UnityEvent();
                return m_Changed;
            }
        }

        public TrackedMonoBehaviourObject() { }

        protected override void PostApplyTrackedProperties()
        {
            m_Changed?.Invoke();
        }
    }
}
