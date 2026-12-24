// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#elif UNITY_IOS && !UNITY_EDITOR
using Unity.Notifications.iOS;
#endif

namespace Unity.Notifications
{
    public enum NotificationsPermissionStatus
    {
        RequestPending = 0,
        Granted = 1,
        Denied = 2,
    }

    public class NotificationsPermissionRequest : CustomYieldInstruction
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private readonly PermissionRequest m_AndroidRequest;

        internal NotificationsPermissionRequest(PermissionRequest request)
        {
            m_AndroidRequest = request;
        }

        public NotificationsPermissionStatus Status
        {
            get
            {
                if (m_AndroidRequest == null)
                    return NotificationsPermissionStatus.Denied;

                switch (m_AndroidRequest.Status)
                {
                    case PermissionStatus.Allowed:
                        return NotificationsPermissionStatus.Granted;
                    case PermissionStatus.RequestPending:
                    case PermissionStatus.NotRequested:
                        return NotificationsPermissionStatus.RequestPending;
                    default:
                        return NotificationsPermissionStatus.Denied;
                }
            }
        }
#elif UNITY_IOS && !UNITY_EDITOR
        private readonly AuthorizationRequest m_IosRequest;
        private NotificationsPermissionStatus m_CachedStatus = NotificationsPermissionStatus.RequestPending;
        private bool m_Resolved;

        internal NotificationsPermissionRequest(AuthorizationRequest request)
        {
            m_IosRequest = request;
        }

        public NotificationsPermissionStatus Status
        {
            get
            {
                if (m_Resolved)
                    return m_CachedStatus;
                if (m_IosRequest == null)
                {
                    m_Resolved = true;
                    m_CachedStatus = NotificationsPermissionStatus.Denied;
                    return m_CachedStatus;
                }
                if (!m_IosRequest.IsFinished)
                    return NotificationsPermissionStatus.RequestPending;

                m_CachedStatus = m_IosRequest.Granted
                    ? NotificationsPermissionStatus.Granted
                    : NotificationsPermissionStatus.Denied;
                m_Resolved = true;
                m_IosRequest.Dispose();
                return m_CachedStatus;
            }
        }
#else
        internal NotificationsPermissionRequest()
        {
        }

        public NotificationsPermissionStatus Status => NotificationsPermissionStatus.RequestPending;
#endif

        public override bool keepWaiting => Status == NotificationsPermissionStatus.RequestPending;
    }
}
