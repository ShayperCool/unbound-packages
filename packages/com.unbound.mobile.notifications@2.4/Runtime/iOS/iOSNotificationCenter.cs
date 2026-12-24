// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.Notifications.iOS
{
    public class iOSNotificationCenter
    {
        public delegate void NotificationReceivedCallback(iOSNotification notification);

        private static NotificationReceivedCallback s_OnNotificationReceived;
        private static NotificationReceivedCallback s_OnRemoteNotificationReceived;

        public static event NotificationReceivedCallback OnNotificationReceived
        {
            add
            {
                s_OnNotificationReceived += value;
#if UNITY_IOS && !UNITY_EDITOR
                iOSNotificationsWrapper.EnsureCallbacksRegistered();
#endif
            }
            remove => s_OnNotificationReceived -= value;
        }

        public static event NotificationReceivedCallback OnRemoteNotificationReceived
        {
            add
            {
                s_OnRemoteNotificationReceived += value;
#if UNITY_IOS && !UNITY_EDITOR
                iOSNotificationsWrapper.EnsureCallbacksRegistered();
#endif
            }
            remove => s_OnRemoteNotificationReceived -= value;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            s_OnNotificationReceived = null;
            s_OnRemoteNotificationReceived = null;
        }

        internal static void DispatchLocalNotificationReceived(iOSNotification notification)
        {
            if (notification != null)
                s_OnNotificationReceived?.Invoke(notification);
        }

        internal static void DispatchRemoteNotificationReceived(iOSNotification notification)
        {
            if (notification != null)
                s_OnRemoteNotificationReceived?.Invoke(notification);
        }

        public static int ApplicationBadge
        {
            get
            {
#if UNITY_IOS && !UNITY_EDITOR
                return iOSNotificationsWrapper.GetApplicationBadge();
#else
                return 0;
#endif
            }
            set
            {
#if UNITY_IOS && !UNITY_EDITOR
                iOSNotificationsWrapper.SetApplicationBadge(value);
#endif
            }
        }

        public static void ScheduleNotification(iOSNotification notification)
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (notification == null)
                return;
            iOSNotificationsWrapper.ScheduleNotification(notification);
#endif
        }

        public static iOSNotification[] GetScheduledNotifications()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return iOSNotificationsWrapper.GetScheduledNotifications();
#else
            return Array.Empty<iOSNotification>();
#endif
        }

        public static iOSNotification[] GetDeliveredNotifications()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return iOSNotificationsWrapper.GetDeliveredNotifications();
#else
            return Array.Empty<iOSNotification>();
#endif
        }

        public static void RemoveScheduledNotification(string identifier)
        {
#if UNITY_IOS && !UNITY_EDITOR
            iOSNotificationsWrapper.RemoveScheduledNotification(identifier);
#endif
        }

        public static void RemoveAllScheduledNotifications()
        {
#if UNITY_IOS && !UNITY_EDITOR
            iOSNotificationsWrapper.RemoveAllScheduledNotifications();
#endif
        }

        public static void RemoveDeliveredNotification(string identifier)
        {
#if UNITY_IOS && !UNITY_EDITOR
            iOSNotificationsWrapper.RemoveDeliveredNotification(identifier);
#endif
        }

        public static void RemoveAllDeliveredNotifications()
        {
#if UNITY_IOS && !UNITY_EDITOR
            iOSNotificationsWrapper.RemoveAllDeliveredNotifications();
#endif
        }

        public static iOSNotificationSettings GetNotificationSettings()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return iOSNotificationsWrapper.GetNotificationSettings();
#else
            return default;
#endif
        }

        public static void SetNotificationCategories(IEnumerable<iOSNotificationCategory> categories)
        {
            if (categories == null)
                throw new NullReferenceException("Notification categories enumerable cannot be null.");

#if UNITY_IOS && !UNITY_EDITOR
            iOSNotificationsWrapper.SetNotificationCategories(categories);
#endif
        }

        public static void OpenNotificationSettings()
        {
#if UNITY_IOS && !UNITY_EDITOR
            iOSNotificationsWrapper.OpenNotificationSettings();
#endif
        }

        public static QueryLastRespondedNotificationOp QueryLastRespondedNotification()
        {
            var op = new QueryLastRespondedNotificationOp();
#if UNITY_IOS && !UNITY_EDITOR
            iOSNotificationsWrapper.QueryLastResponded(out var notif, out var actionId, out var userText);
            op.Complete(notif, actionId, userText);
#endif
            return op;
        }

        [Obsolete("Use QueryLastRespondedNotification instead.")]
        public static iOSNotification GetLastRespondedNotification()
        {
#if UNITY_IOS && !UNITY_EDITOR
            iOSNotificationsWrapper.QueryLastResponded(out var notif, out _, out _);
            return notif;
#else
            return null;
#endif
        }

        [Obsolete("Use QueryLastRespondedNotification instead.")]
        public static string GetLastRespondedNotificationAction()
        {
#if UNITY_IOS && !UNITY_EDITOR
            iOSNotificationsWrapper.QueryLastResponded(out _, out var actionId, out _);
            return actionId;
#else
            return null;
#endif
        }

        [Obsolete("Use QueryLastRespondedNotification instead.")]
        public static string GetLastRespondedNotificationUserText()
        {
#if UNITY_IOS && !UNITY_EDITOR
            iOSNotificationsWrapper.QueryLastResponded(out _, out _, out var userText);
            return userText;
#else
            return null;
#endif
        }
    }
}
