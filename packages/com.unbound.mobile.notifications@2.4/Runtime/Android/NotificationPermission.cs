// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Threading;

namespace Unity.Notifications.Android
{
    public enum PermissionStatus
    {
        NotRequested = 0,
        Allowed = 1,
        Denied = 2,
        DeniedDontAskAgain = 3,
        RequestPending = 4,
        NotificationsBlockedForApp = 5,
    }

    public class PermissionRequest
    {
        private int m_Status;

        public PermissionStatus Status
        {
            get => (PermissionStatus)Volatile.Read(ref m_Status);
            set => Volatile.Write(ref m_Status, (int)value);
        }

        public PermissionRequest()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidNotificationCenter.RequestPostNotificationsPermission(this);
#else
            Volatile.Write(ref m_Status, (int)PermissionStatus.Denied);
#endif
        }
    }
}
