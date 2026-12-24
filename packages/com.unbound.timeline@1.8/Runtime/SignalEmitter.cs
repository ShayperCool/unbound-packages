// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    [Serializable]
    [ExcludeFromPreset]
    [CustomStyle("SignalEmitter")]
    [TimelineHelpURL(typeof(SignalEmitter))]
    public class SignalEmitter : Marker, INotification, INotificationOptionProvider
    {
        [SerializeField]
        private bool m_Retroactive;

        [SerializeField]
        private bool m_EmitOnce;

        [SerializeField]
        private SignalAsset m_Asset;

        public bool retroactive
        {
            get => m_Retroactive;
            set => m_Retroactive = value;
        }

        public bool emitOnce
        {
            get => m_EmitOnce;
            set => m_EmitOnce = value;
        }

        public SignalAsset asset
        {
            get => m_Asset;
            set => m_Asset = value;
        }

        PropertyName INotification.id => m_Asset != null ? new PropertyName(m_Asset.name) : new PropertyName(string.Empty);

        NotificationFlags INotificationOptionProvider.flags =>
            (m_Retroactive ? NotificationFlags.Retroactive : 0) |
            (m_EmitOnce ? NotificationFlags.TriggerOnce : 0) |
            NotificationFlags.TriggerInEditMode;
    }
}
