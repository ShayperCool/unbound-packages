// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Threading;
using UnityEngine;

namespace Unity.Notifications.Android
{
    public enum NotificationStatus
    {
        Unavailable = -1,
        Unknown = 0,
        Scheduled = 1,
        Delivered = 2,
    }

    public class AndroidNotificationCenter
    {
        public static string SETTING_POST_NOTIFICATIONS_PERMISSION =
            "com.unity.androidnotifications.PostNotificationsPermission";

        public delegate void NotificationReceivedCallback(AndroidNotificationIntentData data);

        public static event NotificationReceivedCallback OnNotificationReceived;

        private static int s_NextNotificationId = 1;

#if UNITY_ANDROID && !UNITY_EDITOR
        private static bool s_Initialized;
        private static AndroidJavaObject s_NotificationManager;
        private static NotificationCallback s_NotificationCallback;

        private sealed class PermissionCallbackProxy : AndroidJavaProxy
        {
            private readonly PermissionRequest m_Request;

            public PermissionCallbackProxy(PermissionRequest request)
                : base("com.unity.androidnotifications.PermissionCallback")
            {
                m_Request = request;
            }

            public void onPermissionGranted()
            {
                if (m_Request != null)
                    m_Request.Status = PermissionStatus.Allowed;
            }

            public void onPermissionDenied(bool dontAskAgain)
            {
                if (m_Request != null)
                    m_Request.Status = dontAskAgain
                        ? PermissionStatus.DeniedDontAskAgain
                        : PermissionStatus.Denied;
            }
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            OnNotificationReceived = null;
            Volatile.Write(ref s_NextNotificationId, 1);
#if UNITY_ANDROID && !UNITY_EDITOR
            s_Initialized = false;
            if (s_NotificationManager != null)
            {
                s_NotificationManager.Dispose();
                s_NotificationManager = null;
            }
            s_NotificationCallback = null;
#endif
        }

        internal static void DispatchReceivedNotification(AndroidNotificationIntentData data)
        {
            if (data != null)
                OnNotificationReceived?.Invoke(data);
        }

        private static int GenerateNotificationId()
        {
            while (true)
            {
                int current = Volatile.Read(ref s_NextNotificationId);
                int next = (current >= int.MaxValue - 1 || current < 1) ? 1 : current + 1;
                if (Interlocked.CompareExchange(ref s_NextNotificationId, next, current) == current)
                    return current >= 1 ? current : 1;
            }
        }

        public static PermissionStatus UserPermissionToPost
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                if (!Initialize())
                    return PermissionStatus.Denied;
                return (PermissionStatus)s_NotificationManager.Call<int>("areNotificationsEnabled");
#else
                return PermissionStatus.Denied;
#endif
            }
        }

        public static bool ShouldShowPermissionToPostRationale
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                if (!Initialize())
                    return false;
                return s_NotificationManager.Call<bool>("shouldShowRequestPermissionRationale");
#else
                return false;
#endif
            }
        }

        public static bool UsingExactScheduling
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                if (!Initialize())
                    return false;
                return s_NotificationManager.Call<bool>("canScheduleExactAlarms");
#else
                return false;
#endif
            }
        }

        public static bool IgnoringBatteryOptimizations
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                if (!Initialize())
                    return false;
                return s_NotificationManager.Call<bool>("isIgnoringBatteryOptimizations");
#else
                return false;
#endif
            }
        }

        public static bool Initialize()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (s_Initialized)
                return s_NotificationManager != null;

            s_Initialized = true;
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var managerClass = new AndroidJavaClass("com.unity.androidnotifications.UnityNotificationManager"))
                {
                    if (activity == null)
                        return false;

                    s_NotificationManager = managerClass.CallStatic<AndroidJavaObject>("getNotificationManagerImpl", activity);
                    if (s_NotificationManager == null)
                        return false;

                    AndroidReceivedNotificationMainThreadDispatcher.EnsureInstance();
                    s_NotificationCallback = new NotificationCallback();
                    s_NotificationManager.Call("setNotificationCallback", s_NotificationCallback);
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("AndroidNotificationCenter.Initialize failed: " + ex.Message);
                s_NotificationManager = null;
                return false;
            }
#else
            return false;
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        internal static void RequestPostNotificationsPermission(PermissionRequest request)
        {
            if (request == null)
                return;

            if (!Initialize())
            {
                request.Status = PermissionStatus.Denied;
                return;
            }

            try
            {
                var current = (PermissionStatus)s_NotificationManager.Call<int>("areNotificationsEnabled");
                if (current == PermissionStatus.Allowed || current == PermissionStatus.NotificationsBlockedForApp)
                {
                    request.Status = current;
                    return;
                }

                // Set RequestPending BEFORE launching async UI thread request so callback cannot be overwritten.
                request.Status = PermissionStatus.RequestPending;
                var proxy = new PermissionCallbackProxy(request);
                bool launched = s_NotificationManager.Call<bool>("requestNotificationPermission", proxy);
                if (!launched && request.Status == PermissionStatus.RequestPending)
                {
                    request.Status = (PermissionStatus)s_NotificationManager.Call<int>("areNotificationsEnabled");
                }
            }
            catch (Exception)
            {
                request.Status = PermissionStatus.Denied;
            }
        }

        internal static AndroidNotificationIntentData BuildIntentDataFromNativeNotification(AndroidJavaObject nativeNotification)
        {
            if (nativeNotification == null || s_NotificationManager == null)
                return null;

            int id = s_NotificationManager.Call<int>("getNotificationId", nativeNotification);
            string channelId = s_NotificationManager.Call<string>("getNotificationChannelId", nativeNotification);
            string title = s_NotificationManager.Call<string>("getNotificationTitle", nativeNotification);
            string text = s_NotificationManager.Call<string>("getNotificationText", nativeNotification);
            string smallIcon = s_NotificationManager.Call<string>("getNotificationSmallIcon", nativeNotification);
            string largeIcon = s_NotificationManager.Call<string>("getNotificationLargeIcon", nativeNotification);
            string intentData = s_NotificationManager.Call<string>("getNotificationData", nativeNotification);
            long fireMs = s_NotificationManager.Call<long>("getNotificationFireTime", nativeNotification);
            long repeatMs = s_NotificationManager.Call<long>("getNotificationRepeatInterval", nativeNotification);
            int style = s_NotificationManager.Call<int>("getNotificationStyle", nativeNotification);
            int colorArgb = s_NotificationManager.Call<int>("getNotificationColor", nativeNotification);
            int number = s_NotificationManager.Call<int>("getNotificationNumber", nativeNotification);
            bool autoCancel = s_NotificationManager.Call<bool>("getNotificationAutoCancel", nativeNotification);
            bool usesStopwatch = s_NotificationManager.Call<bool>("getNotificationUsesStopwatch", nativeNotification);
            string group = s_NotificationManager.Call<string>("getNotificationGroup", nativeNotification);
            bool groupSummary = s_NotificationManager.Call<bool>("getNotificationGroupSummary", nativeNotification);
            int groupAlert = s_NotificationManager.Call<int>("getNotificationGroupAlertBehaviour", nativeNotification);
            string sortKey = s_NotificationManager.Call<string>("getNotificationSortKey", nativeNotification);
            bool showTimestamp = s_NotificationManager.Call<bool>("getNotificationShowTimestamp", nativeNotification);
            long customTsMs = s_NotificationManager.Call<long>("getNotificationCustomTimestamp", nativeNotification);
            bool showInForeground = s_NotificationManager.Call<bool>("getNotificationShowInForeground", nativeNotification);

            var notif = new AndroidNotification(
                title ?? string.Empty,
                text ?? string.Empty,
                AndroidNotificationExtensions.FromUnixMilliseconds(fireMs))
            {
                SmallIcon = smallIcon ?? string.Empty,
                LargeIcon = largeIcon ?? string.Empty,
                IntentData = intentData ?? string.Empty,
                RepeatInterval = repeatMs >= 0 ? TimeSpan.FromMilliseconds(repeatMs) : (TimeSpan?)null,
                Color = colorArgb != 0 ? AndroidNotificationExtensions.FromAndroidArgb(colorArgb) : (Color?)null,
                Number = number,
                ShouldAutoCancel = autoCancel,
                UsesStopwatch = usesStopwatch,
                Group = group ?? string.Empty,
                GroupSummary = groupSummary,
                GroupAlertBehaviour = (GroupAlertBehaviours)groupAlert,
                SortKey = sortKey ?? string.Empty,
                ShowTimestamp = showTimestamp,
                ShowInForeground = showInForeground,
                Style = (NotificationStyle)style,
            };

            if (customTsMs >= 0)
            {
                notif.CustomTimestamp = AndroidNotificationExtensions.FromUnixMilliseconds(customTsMs);
            }

            string bpPic = s_NotificationManager.Call<string>("getNotificationBigPicture", nativeNotification);
            string bpLarge = s_NotificationManager.Call<string>("getNotificationBigPictureLargeIcon", nativeNotification);
            string bpTitle = s_NotificationManager.Call<string>("getNotificationBigPictureContentTitle", nativeNotification);
            string bpDesc = s_NotificationManager.Call<string>("getNotificationBigPictureContentDesc", nativeNotification);
            string bpSummary = s_NotificationManager.Call<string>("getNotificationBigPictureSummary", nativeNotification);
            bool bpCollapsed = s_NotificationManager.Call<bool>("getNotificationBigPictureShowCollapsed", nativeNotification);
            if (!string.IsNullOrEmpty(bpPic) || !string.IsNullOrEmpty(bpLarge) ||
                !string.IsNullOrEmpty(bpTitle) || !string.IsNullOrEmpty(bpDesc) ||
                !string.IsNullOrEmpty(bpSummary) || bpCollapsed)
            {
                var preservedStyle = notif.Style;
                notif.BigPicture = new BigPictureStyle
                {
                    Picture = bpPic,
                    LargeIcon = bpLarge,
                    ContentTitle = bpTitle,
                    ContentDescription = bpDesc,
                    SummaryText = bpSummary,
                    ShowWhenCollapsed = bpCollapsed,
                };
                notif.Style = preservedStyle;
            }

            return new AndroidNotificationIntentData(id, channelId, notif)
            {
                NativeNotification = nativeNotification
            };
        }
#endif

        public static void RegisterNotificationChannelGroup(AndroidNotificationChannelGroup group)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize())
                return;
            s_NotificationManager.Call("registerNotificationChannelGroup", group.Id, group.Name, group.Description);
#endif
        }

        public static void DeleteNotificationChannelGroup(string id)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize() || string.IsNullOrEmpty(id))
                return;
            s_NotificationManager.Call("deleteNotificationChannelGroup", id);
#endif
        }

        public static void RegisterNotificationChannel(AndroidNotificationChannel channel)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize())
                return;
            s_NotificationManager.Call(
                "registerNotificationChannel",
                channel.Id,
                channel.Name,
                (int)channel.Importance,
                channel.Description,
                channel.EnableLights,
                channel.EnableVibration,
                channel.CanBypassDnd,
                channel.CanShowBadge,
                channel.VibrationPattern,
                (int)channel.LockScreenVisibility,
                channel.Group);
#endif
        }

        public static AndroidNotificationChannel GetNotificationChannel(string channelId)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (string.IsNullOrEmpty(channelId))
                return default;
            var channels = GetNotificationChannels();
            for (int i = 0; i < channels.Length; i++)
            {
                if (string.Equals(channels[i].Id, channelId, StringComparison.Ordinal))
                    return channels[i];
            }
            return default;
#else
            return default;
#endif
        }

        public static AndroidNotificationChannel[] GetNotificationChannels()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize())
                return Array.Empty<AndroidNotificationChannel>();

            var nativeChannels = s_NotificationManager.Call<AndroidJavaObject[]>("getNotificationChannels");
            if (nativeChannels == null || nativeChannels.Length == 0)
                return Array.Empty<AndroidNotificationChannel>();

            var result = new AndroidNotificationChannel[nativeChannels.Length];
            for (int i = 0; i < nativeChannels.Length; i++)
            {
                using (var ch = nativeChannels[i])
                {
                    if (ch == null)
                        continue;
                    result[i] = new AndroidNotificationChannel
                    {
                        Id = ch.Get<string>("id"),
                        Name = ch.Get<string>("name"),
                        Importance = (Importance)ch.Get<int>("importance"),
                        Description = ch.Get<string>("description"),
                        EnableLights = ch.Get<bool>("enableLights"),
                        EnableVibration = ch.Get<bool>("enableVibration"),
                        CanBypassDnd = ch.Get<bool>("canBypassDnd"),
                        CanShowBadge = ch.Get<bool>("canShowBadge"),
                        VibrationPattern = ch.Get<long[]>("vibrationPattern"),
                        LockScreenVisibility = (LockScreenVisibility)ch.Get<int>("lockscreenVisibility"),
                        Group = ch.Get<string>("group"),
                        Enabled = ch.Get<bool>("enabled"),
                    };
                }
            }
            return result;
#else
            return Array.Empty<AndroidNotificationChannel>();
#endif
        }

        public static void DeleteNotificationChannel(string channelId)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize() || string.IsNullOrEmpty(channelId))
                return;
            s_NotificationManager.Call("deleteNotificationChannel", channelId);
#endif
        }

        public static int SendNotification(AndroidNotification notification, string channelId)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize())
                return -1;

            using (var builder = CreateNotificationBuilder(notification, channelId))
            {
                if (builder == null)
                    return -1;
                SendNotification(builder, out int id);
                return id;
            }
#else
            return -1;
#endif
        }

        public static void SendNotificationWithExplicitID(AndroidNotification notification, string channelId, int id)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize())
                return;

            using (var builder = CreateNotificationBuilder(id, notification, channelId))
            {
                if (builder != null)
                    SendNotification(builder);
            }
#endif
        }

        public static void SendNotification(AndroidJavaObject notificationBuilder)
        {
            SendNotification(notificationBuilder, out _);
        }

        public static void SendNotification(AndroidJavaObject notificationBuilder, out int id)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize() || notificationBuilder == null)
            {
                id = -1;
                return;
            }
            id = s_NotificationManager.Call<int>("scheduleNotification", notificationBuilder);
#else
            id = -1;
#endif
        }

        public static void UpdateScheduledNotification(int id, AndroidNotification notification, string channelId)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize())
                return;
            if (CheckScheduledNotificationStatus(id) == NotificationStatus.Scheduled)
                SendNotificationWithExplicitID(notification, channelId, id);
#endif
        }

        public static AndroidJavaObject CreateNotificationBuilder(AndroidNotification notification, string channelId)
        {
            return CreateNotificationBuilder(GenerateNotificationId(), notification, channelId);
        }

        public static AndroidJavaObject CreateNotificationBuilder(int id, AndroidNotification notification, string channelId)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize())
                return null;

            long fireTimeMs = notification.FireTime.ToUnixMilliseconds();
            long repeatMs = notification.RepeatInterval.HasValue
                ? (long)notification.RepeatInterval.Value.TotalMilliseconds
                : -1L;
            long customTimestampMs = notification.CustomTimestamp.ToUnixMilliseconds();
            int colorArgb = notification.Color.HasValue
                ? notification.Color.Value.ToAndroidArgb()
                : 0;

            bool hasBigPic = notification.BigPicture.HasValue;
            BigPictureStyle bp = hasBigPic ? notification.BigPicture.Value : default;

            return s_NotificationManager.Call<AndroidJavaObject>(
                "createNotificationBuilder",
                id,
                channelId ?? string.Empty,
                notification.Title ?? string.Empty,
                notification.Text ?? string.Empty,
                notification.SmallIcon ?? string.Empty,
                notification.LargeIcon ?? string.Empty,
                fireTimeMs,
                repeatMs,
                (int)notification.Style,
                colorArgb,
                notification.Number,
                notification.ShouldAutoCancel,
                notification.UsesStopwatch,
                notification.Group ?? string.Empty,
                notification.GroupSummary,
                (int)notification.GroupAlertBehaviour,
                notification.SortKey ?? string.Empty,
                notification.IntentData ?? string.Empty,
                notification.ShowTimestamp,
                customTimestampMs,
                notification.ShowInForeground,
                hasBigPic ? (bp.Picture ?? string.Empty) : string.Empty,
                hasBigPic ? (bp.LargeIcon ?? string.Empty) : string.Empty,
                hasBigPic ? (bp.ContentTitle ?? string.Empty) : string.Empty,
                hasBigPic ? (bp.ContentDescription ?? string.Empty) : string.Empty,
                hasBigPic ? (bp.SummaryText ?? string.Empty) : string.Empty,
                hasBigPic && bp.ShowWhenCollapsed);
#else
            return null;
#endif
        }

        public static void CancelNotification(int id)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize())
                return;
            s_NotificationManager.Call("cancelPendingNotification", id);
            s_NotificationManager.Call("cancelDisplayedNotification", id);
#endif
        }

        public static void CancelScheduledNotification(int id)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize())
                return;
            s_NotificationManager.Call("cancelPendingNotification", id);
#endif
        }

        public static void CancelDisplayedNotification(int id)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize())
                return;
            s_NotificationManager.Call("cancelDisplayedNotification", id);
#endif
        }

        public static void CancelAllNotifications()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize())
                return;
            s_NotificationManager.Call("cancelAllPendingNotificationIntents");
            s_NotificationManager.Call("cancelAllNotifications");
#endif
        }

        public static void CancelAllScheduledNotifications()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize())
                return;
            s_NotificationManager.Call("cancelAllPendingNotificationIntents");
#endif
        }

        public static void CancelAllDisplayedNotifications()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize())
                return;
            s_NotificationManager.Call("cancelAllNotifications");
#endif
        }

        public static NotificationStatus CheckScheduledNotificationStatus(int id)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize())
                return NotificationStatus.Unavailable;
            return (NotificationStatus)s_NotificationManager.Call<int>("checkNotificationStatus", id);
#else
            return NotificationStatus.Unavailable;
#endif
        }

        public static AndroidNotificationIntentData GetLastNotificationIntent()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize())
                return null;
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                if (activity == null)
                    return null;
                using (var intent = activity.Call<AndroidJavaObject>("getIntent"))
                {
                    if (intent == null)
                        return null;
                    var nativeNotif = s_NotificationManager.Call<AndroidJavaObject>("getNotificationFromIntent", intent);
                    return BuildIntentDataFromNativeNotification(nativeNotif);
                }
            }
#else
            return null;
#endif
        }

        public static void OpenNotificationSettings(string channelId = null)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize())
                return;
            s_NotificationManager.Call("showNotificationSettings", channelId);
#endif
        }

        public static void RequestExactScheduling()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize())
                return;
            s_NotificationManager.Call("requestExactAlarmPermission");
#endif
        }

        public static void RequestIgnoreBatteryOptimizations()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Initialize())
                return;
            s_NotificationManager.Call("requestIgnoreBatteryOptimizations");
#endif
        }
    }
}
