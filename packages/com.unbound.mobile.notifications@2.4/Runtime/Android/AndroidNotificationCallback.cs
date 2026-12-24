// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEngine;

namespace Unity.Notifications.Android
{
#if UNITY_ANDROID && !UNITY_EDITOR
    internal class NotificationCallback : AndroidJavaProxy
    {
        public NotificationCallback()
            : base("com.unity.androidnotifications.NotificationCallback")
        {
        }

        public void onSentNotification(AndroidJavaObject notification)
        {
            if (notification == null)
                return;

            var intentData = AndroidNotificationCenter.BuildIntentDataFromNativeNotification(notification);
            if (intentData != null)
                AndroidReceivedNotificationMainThreadDispatcher.EnqueueNotification(intentData);
        }
    }
#else
    internal class NotificationCallback
    {
    }
#endif
}
