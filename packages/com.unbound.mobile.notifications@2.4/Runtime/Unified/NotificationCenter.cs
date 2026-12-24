// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Globalization;
using System.Threading;
using UnityEngine;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#else
using Unity.Notifications.iOS;
#endif

namespace Unity.Notifications
{
    [Flags]
    public enum NotificationPresentation
    {
        Alert = 1,
        Badge = 2,
        Sound = 4,
        Vibrate = 8,
    }

    public enum NotificationSettingsSection
    {
        Application = 0,
        Category = 1,
    }

    public struct NotificationCenterArgs
    {
        public string AndroidChannelId { get; set; }
        public string AndroidChannelName { get; set; }
        public string AndroidChannelDescription { get; set; }
        public NotificationPresentation PresentationOptions { get; set; }

        public static NotificationCenterArgs Default => new NotificationCenterArgs
        {
            AndroidChannelId = null,
            AndroidChannelName = null,
            AndroidChannelDescription = null,
            PresentationOptions = NotificationPresentation.Badge | NotificationPresentation.Sound,
        };
    }

    public static class NotificationCenter
    {
        public delegate void NotificationReceivedCallback(Notification notification);

        private static NotificationReceivedCallback s_OnNotificationReceived;
        private static bool s_PlatformCallbackSubscribed;
        private static NotificationCenterArgs s_Args = NotificationCenterArgs.Default;
        private static int s_NextGeneratedId = 1;

        public static event NotificationReceivedCallback OnNotificationReceived
        {
            add
            {
                bool wasEmpty = s_OnNotificationReceived == null;
                s_OnNotificationReceived += value;
                if (wasEmpty && s_OnNotificationReceived != null && !s_PlatformCallbackSubscribed)
                {
                    SubscribePlatformCallback();
                    s_PlatformCallbackSubscribed = true;
                }
            }
            remove
            {
                s_OnNotificationReceived -= value;
                if (s_OnNotificationReceived == null && s_PlatformCallbackSubscribed)
                {
                    UnsubscribePlatformCallback();
                    s_PlatformCallbackSubscribed = false;
                }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            if (s_PlatformCallbackSubscribed)
            {
                UnsubscribePlatformCallback();
                s_PlatformCallbackSubscribed = false;
            }
            s_OnNotificationReceived = null;
            s_Args = NotificationCenterArgs.Default;
            s_NextGeneratedId = 1;
        }

        private static void SubscribePlatformCallback()
        {
#if UNITY_ANDROID
            AndroidNotificationCenter.OnNotificationReceived += HandleAndroidNotificationReceived;
#else
            iOSNotificationCenter.OnNotificationReceived += HandleiOSNotificationReceived;
#endif
        }

        private static void UnsubscribePlatformCallback()
        {
#if UNITY_ANDROID
            AndroidNotificationCenter.OnNotificationReceived -= HandleAndroidNotificationReceived;
#else
            iOSNotificationCenter.OnNotificationReceived -= HandleiOSNotificationReceived;
#endif
        }

#if UNITY_ANDROID
        private static void HandleAndroidNotificationReceived(AndroidNotificationIntentData data)
        {
            var handler = s_OnNotificationReceived;
            if (handler != null && data != null)
                handler(Notification.FromAndroid(data));
        }
#else
        private static void HandleiOSNotificationReceived(iOSNotification notification)
        {
            var handler = s_OnNotificationReceived;
            if (handler != null && notification != null)
                handler(Notification.FromiOS(notification));
        }
#endif

        [Obsolete("Use QueryLastRespondedNotification instead.")]
        public static Notification? LastRespondedNotification
        {
            get
            {
#if UNITY_ANDROID
                var intent = AndroidNotificationCenter.GetLastNotificationIntent();
                return intent != null ? Notification.FromAndroid(intent) : (Notification?)null;
#else
                #pragma warning disable CS0618
                var ios = iOSNotificationCenter.GetLastRespondedNotification();
                #pragma warning restore CS0618
                return ios != null ? Notification.FromiOS(ios) : (Notification?)null;
#endif
            }
        }

        public static void Initialize(NotificationCenterArgs args)
        {
            s_Args = args;
#if UNITY_ANDROID
            AndroidNotificationCenter.Initialize();
            if (!string.IsNullOrEmpty(args.AndroidChannelId) &&
                !string.IsNullOrEmpty(args.AndroidChannelName) &&
                !string.IsNullOrEmpty(args.AndroidChannelDescription))
            {
                var channel = new AndroidNotificationChannel(
                    args.AndroidChannelId,
                    args.AndroidChannelName,
                    args.AndroidChannelDescription,
                    Importance.Default)
                {
                    CanShowBadge = (args.PresentationOptions & NotificationPresentation.Badge) != 0,
                    EnableVibration = (args.PresentationOptions & NotificationPresentation.Vibrate) != 0,
                };
                AndroidNotificationCenter.RegisterNotificationChannel(channel);
            }
#endif
        }

        public static NotificationsPermissionRequest RequestPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new NotificationsPermissionRequest(new PermissionRequest());
#elif UNITY_IOS && !UNITY_EDITOR
            AuthorizationOption authOpts = 0;
            if ((s_Args.PresentationOptions & NotificationPresentation.Alert) != 0)
                authOpts |= AuthorizationOption.Alert;
            if ((s_Args.PresentationOptions & NotificationPresentation.Badge) != 0)
                authOpts |= AuthorizationOption.Badge;
            if ((s_Args.PresentationOptions & NotificationPresentation.Sound) != 0)
                authOpts |= AuthorizationOption.Sound;
            if (authOpts == 0)
                authOpts = AuthorizationOption.Alert | AuthorizationOption.Badge | AuthorizationOption.Sound;
            return new NotificationsPermissionRequest(new AuthorizationRequest(authOpts, false));
#else
            return new NotificationsPermissionRequest();
#endif
        }

        public static int ScheduleNotification<T>(Notification notification, T schedule)
            where T : NotificationSchedule
        {
            return ScheduleNotification(notification, null, schedule);
        }

        public static int ScheduleNotification<T>(Notification notification, string category, T schedule)
            where T : NotificationSchedule
        {
            int id = notification.Identifier ?? Interlocked.Increment(ref s_NextGeneratedId);
#if UNITY_ANDROID
            var android = (AndroidNotification)notification;
            schedule.Schedule(ref android);
            string channelId = !string.IsNullOrEmpty(category) ? category : s_Args.AndroidChannelId;
            if (notification.Identifier.HasValue)
            {
                AndroidNotificationCenter.SendNotificationWithExplicitID(android, channelId, id);
                return id;
            }
            int nativeId = AndroidNotificationCenter.SendNotification(android, channelId);
            return nativeId >= 0 ? nativeId : id;
#else
            var ios = (iOSNotification)notification;
            ios.Identifier = id.ToString(CultureInfo.InvariantCulture);
            if (!string.IsNullOrEmpty(category))
                ios.CategoryIdentifier = category;

            PresentationOption pres = PresentationOption.None;
            if ((s_Args.PresentationOptions & NotificationPresentation.Alert) != 0)
                pres |= PresentationOption.Alert | PresentationOption.Banner | PresentationOption.List;
            if ((s_Args.PresentationOptions & NotificationPresentation.Badge) != 0)
                pres |= PresentationOption.Badge;
            if ((s_Args.PresentationOptions & NotificationPresentation.Sound) != 0)
                pres |= PresentationOption.Sound;
            ios.ForegroundPresentationOption = pres;

            schedule.Schedule(ref ios);
            iOSNotificationCenter.ScheduleNotification(ios);
            return id;
#endif
        }

        public static void CancelScheduledNotification(int id)
        {
#if UNITY_ANDROID
            AndroidNotificationCenter.CancelScheduledNotification(id);
#else
            iOSNotificationCenter.RemoveScheduledNotification(id.ToString(CultureInfo.InvariantCulture));
#endif
        }

        public static void CancelAllScheduledNotifications()
        {
#if UNITY_ANDROID
            AndroidNotificationCenter.CancelAllScheduledNotifications();
#else
            iOSNotificationCenter.RemoveAllScheduledNotifications();
#endif
        }

        public static void CancelDeliveredNotification(int id)
        {
#if UNITY_ANDROID
            AndroidNotificationCenter.CancelDisplayedNotification(id);
#else
            iOSNotificationCenter.RemoveDeliveredNotification(id.ToString(CultureInfo.InvariantCulture));
#endif
        }

        public static void CancelAllDeliveredNotifications()
        {
#if UNITY_ANDROID
            AndroidNotificationCenter.CancelAllDisplayedNotifications();
#else
            iOSNotificationCenter.RemoveAllDeliveredNotifications();
#endif
        }

        public static void ClearBadge()
        {
#if !UNITY_ANDROID
            iOSNotificationCenter.ApplicationBadge = 0;
#endif
        }

        public static void OpenNotificationSettings(
            NotificationSettingsSection section = NotificationSettingsSection.Application)
        {
#if UNITY_ANDROID
            string channelId = section == NotificationSettingsSection.Category ? s_Args.AndroidChannelId : null;
            AndroidNotificationCenter.OpenNotificationSettings(channelId);
#else
            iOSNotificationCenter.OpenNotificationSettings();
#endif
        }

        public static QueryLastRespondedNotificationOp QueryLastRespondedNotification()
        {
#if UNITY_ANDROID
            return new QueryLastRespondedNotificationOp();
#else
            return new QueryLastRespondedNotificationOp(iOSNotificationCenter.QueryLastRespondedNotification());
#endif
        }
    }
}
