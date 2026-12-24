// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEngine;

namespace Unity.Notifications.Android
{
    public class AndroidNotificationIntentData
    {
        public int Id { get; }
        public string Channel { get; }
        public AndroidNotification Notification { get; }
        public AndroidJavaObject NativeNotification { get; internal set; }

        public AndroidNotificationIntentData(int id, string channelId, AndroidNotification notification)
        {
            Id = id;
            Channel = channelId;
            Notification = notification;
            NativeNotification = null;
        }
    }
}
