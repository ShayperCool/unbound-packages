// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;

namespace Unity.Notifications.iOS
{
    internal class iOSNotificationsWrapper : MonoBehaviour
    {
#if UNITY_IOS && !UNITY_EDITOR
        [StructLayout(LayoutKind.Sequential)]
        internal struct NativeNotificationData
        {
            public IntPtr identifier;
            public IntPtr title;
            public IntPtr body;
            public IntPtr subtitle;
            public int badge;
            public IntPtr categoryIdentifier;
            public IntPtr threadIdentifier;
            public IntPtr data;
            public int showInForeground;
            public int foregroundPresentationOptions;
            public int triggerType;
            public int timeIntervalSeconds;
            public int repeats;
            public int year;
            public int month;
            public int day;
            public int hour;
            public int minute;
            public int second;
            public int utcTime;
            public double latitude;
            public double longitude;
            public float radius;
            public int notifyOnEntry;
            public int notifyOnExit;
            public int soundType;
            public IntPtr soundName;
            public float soundVolume;
            public int hasSoundVolume;
            public int interruptionLevel;
            public double relevanceScore;
            public IntPtr userInfoKeys;
            public IntPtr userInfoValues;
            public int userInfoCount;
            public IntPtr attachmentIds;
            public IntPtr attachmentUrls;
            public int attachmentCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct NativeActionData
        {
            public IntPtr id;
            public IntPtr title;
            public int options;
            public IntPtr systemImageName;
            public IntPtr templateImageName;
            public int isTextInput;
            public IntPtr textInputButtonTitle;
            public IntPtr textInputPlaceholder;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct NativeCategoryData
        {
            public IntPtr id;
            public int options;
            public IntPtr hiddenPreviewsBodyPlaceholder;
            public IntPtr summaryFormat;
            public IntPtr actions;
            public int actionCount;
            public IntPtr intentIdentifiers;
            public int intentCount;
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void AuthCompletionDelegate(int requestId, int granted, IntPtr error, IntPtr deviceToken);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void NotificationReceivedDelegate(IntPtr nativeNotification, int isRemote);

        private struct QueuedNotification
        {
            public iOSNotification Notification;
            public bool IsRemote;
        }

        private static readonly object s_QueueLock = new object();
        private static List<QueuedNotification> s_PendingQueue = new List<QueuedNotification>();
        private static List<QueuedNotification> s_DispatchBuffer = new List<QueuedNotification>();
        private static int s_PendingCount;
        private static iOSNotificationsWrapper s_Instance;
        private static bool s_CallbacksRegistered;

        private static readonly AuthCompletionDelegate s_AuthCallback = OnNativeAuthCompleted;
        private static readonly NotificationReceivedDelegate s_ReceivedCallback = OnNativeNotificationReceived;

        [DllImport("__Internal")]
        private static extern void _UnboundNotificationSetCallbacks(
            AuthCompletionDelegate authCallback,
            NotificationReceivedDelegate receivedCallback);

        [DllImport("__Internal")]
        private static extern void _UnboundNotificationRequestAuthorization(int requestId, int options, int registerRemote);

        [DllImport("__Internal")]
        private static extern int _UnboundNotificationIsRegisteredForRemote();

        [DllImport("__Internal")]
        private static extern void _UnboundNotificationUnregisterForRemote();

        [DllImport("__Internal")]
        private static extern int _UnboundNotificationGetApplicationBadge();

        [DllImport("__Internal")]
        private static extern void _UnboundNotificationSetApplicationBadge(int badge);

        [DllImport("__Internal")]
        private static extern iOSNotificationSettings _UnboundNotificationGetSettings();

        [DllImport("__Internal")]
        private static extern void _UnboundNotificationSchedule(ref NativeNotificationData data);

        [DllImport("__Internal")]
        private static extern IntPtr _UnboundNotificationGetScheduled(out int count);

        [DllImport("__Internal")]
        private static extern IntPtr _UnboundNotificationGetDelivered(out int count);

        [DllImport("__Internal")]
        private static extern void _UnboundNotificationFreeNotificationList(IntPtr list, int count);

        [DllImport("__Internal")]
        private static extern void _UnboundNotificationRemoveScheduled(string identifier);

        [DllImport("__Internal")]
        private static extern void _UnboundNotificationRemoveAllScheduled();

        [DllImport("__Internal")]
        private static extern void _UnboundNotificationRemoveDelivered(string identifier);

        [DllImport("__Internal")]
        private static extern void _UnboundNotificationRemoveAllDelivered();

        [DllImport("__Internal")]
        private static extern void _UnboundNotificationSetCategories(IntPtr categories, int count);

        [DllImport("__Internal")]
        private static extern void _UnboundNotificationOpenSettings();

        [DllImport("__Internal")]
        private static extern IntPtr _UnboundNotificationGetLastResponded(out IntPtr actionId, out IntPtr userText);

        [DllImport("__Internal")]
        private static extern void _UnboundNotificationFreeString(IntPtr ptr);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            lock (s_QueueLock)
            {
                s_PendingQueue.Clear();
                s_DispatchBuffer.Clear();
                Volatile.Write(ref s_PendingCount, 0);
            }
            s_Instance = null;
            s_CallbacksRegistered = false;
            AuthorizationRequest.ResetStaticState();
        }

        internal static void EnsureCallbacksRegistered()
        {
            if (s_Instance == null && Application.isPlaying)
            {
                var go = new GameObject("iOSNotificationsWrapper");
                go.hideFlags = HideFlags.HideAndDontSave;
                DontDestroyOnLoad(go);
                s_Instance = go.AddComponent<iOSNotificationsWrapper>();
            }
            if (!s_CallbacksRegistered)
            {
                s_CallbacksRegistered = true;
                _UnboundNotificationSetCallbacks(s_AuthCallback, s_ReceivedCallback);
            }
        }

        [AOT.MonoPInvokeCallback(typeof(AuthCompletionDelegate))]
        private static void OnNativeAuthCompleted(int requestId, int granted, IntPtr errorPtr, IntPtr tokenPtr)
        {
            string error = errorPtr != IntPtr.Zero ? Marshal.PtrToStringUTF8(errorPtr) : null;
            string token = tokenPtr != IntPtr.Zero ? Marshal.PtrToStringUTF8(tokenPtr) : null;
            AuthorizationRequest.CompleteRequest(requestId, granted != 0, error, token);
        }

        [AOT.MonoPInvokeCallback(typeof(NotificationReceivedDelegate))]
        private static void OnNativeNotificationReceived(IntPtr nativeNotificationPtr, int isRemote)
        {
            if (nativeNotificationPtr == IntPtr.Zero)
                return;

            var native = Marshal.PtrToStructure<NativeNotificationData>(nativeNotificationPtr);
            var managed = FromNativeNotification(ref native);
            lock (s_QueueLock)
            {
                s_PendingQueue.Add(new QueuedNotification
                {
                    Notification = managed,
                    IsRemote = isRemote != 0,
                });
                Volatile.Write(ref s_PendingCount, s_PendingQueue.Count);
            }
        }

        private void Awake()
        {
            if (s_Instance == null)
                s_Instance = this;
        }

        private void OnDestroy()
        {
            if (s_Instance == this)
                s_Instance = null;
        }

        private void Update()
        {
            if (Volatile.Read(ref s_PendingCount) == 0)
                return;

            List<QueuedNotification> toDispatch;
            lock (s_QueueLock)
            {
                if (s_PendingQueue.Count == 0)
                {
                    Volatile.Write(ref s_PendingCount, 0);
                    return;
                }

                toDispatch = s_PendingQueue;
                s_PendingQueue = s_DispatchBuffer;
                s_DispatchBuffer = toDispatch;
                s_PendingQueue.Clear();
                Volatile.Write(ref s_PendingCount, 0);
            }

            try
            {
                for (int i = 0; i < toDispatch.Count; i++)
                {
                    var item = toDispatch[i];
                    if (item.IsRemote)
                        iOSNotificationCenter.DispatchRemoteNotificationReceived(item.Notification);
                    else
                        iOSNotificationCenter.DispatchLocalNotificationReceived(item.Notification);
                }
            }
            finally
            {
                toDispatch.Clear();
            }
        }

        internal static void RequestAuthorization(int requestId, int options, bool registerForRemote)
        {
            EnsureCallbacksRegistered();
            _UnboundNotificationRequestAuthorization(requestId, options, registerForRemote ? 1 : 0);
        }

        internal static bool IsRegisteredForRemoteNotifications()
        {
            return _UnboundNotificationIsRegisteredForRemote() != 0;
        }

        internal static void UnregisterForRemoteNotifications()
        {
            _UnboundNotificationUnregisterForRemote();
        }

        internal static int GetApplicationBadge()
        {
            return _UnboundNotificationGetApplicationBadge();
        }

        internal static void SetApplicationBadge(int badge)
        {
            _UnboundNotificationSetApplicationBadge(badge);
        }

        internal static iOSNotificationSettings GetNotificationSettings()
        {
            return _UnboundNotificationGetSettings();
        }

        internal static void ScheduleNotification(iOSNotification notification)
        {
            if (notification == null)
                return;

            EnsureCallbacksRegistered();
            var allocated = new List<IntPtr>(16);
            var native = default(NativeNotificationData);

            try
            {
                native.identifier = AllocUtf8(notification.Identifier ?? string.Empty, allocated);
                native.title = AllocUtf8(notification.Title ?? string.Empty, allocated);
                native.body = AllocUtf8(notification.Body ?? string.Empty, allocated);
                native.subtitle = AllocUtf8(notification.Subtitle ?? string.Empty, allocated);
                native.badge = notification.Badge;
                native.categoryIdentifier = AllocUtf8(notification.CategoryIdentifier ?? string.Empty, allocated);
                native.threadIdentifier = AllocUtf8(notification.ThreadIdentifier ?? string.Empty, allocated);
                native.data = AllocUtf8(notification.Data ?? string.Empty, allocated);
                native.showInForeground = notification.ShowInForeground ? 1 : 0;
                native.foregroundPresentationOptions = (int)notification.ForegroundPresentationOption;
                native.triggerType = (int)notification.TriggerType;
                native.soundType = (int)notification.SoundType;
                native.soundName = notification.SoundName != null ? AllocUtf8(notification.SoundName, allocated) : IntPtr.Zero;
                native.soundVolume = notification.SoundVolume ?? 0f;
                native.hasSoundVolume = notification.SoundVolume.HasValue ? 1 : 0;
                native.interruptionLevel = (int)notification.InterruptionLevel;
                native.relevanceScore = notification.RelevanceScore;

                switch (notification.TriggerType)
                {
                    case iOSNotificationTriggerType.TimeInterval:
                        var ti = notification.TimeIntervalTrigger;
                        native.timeIntervalSeconds = ti.TimeIntervalSeconds;
                        native.repeats = ti.Repeats ? 1 : 0;
                        break;
                    case iOSNotificationTriggerType.Calendar:
                        var cal = notification.CalendarTrigger;
                        native.year = cal.Year ?? -1;
                        native.month = cal.Month ?? -1;
                        native.day = cal.Day ?? -1;
                        native.hour = cal.Hour ?? -1;
                        native.minute = cal.Minute ?? -1;
                        native.second = cal.Second ?? -1;
                        native.utcTime = cal.UtcTime ? 1 : 0;
                        native.repeats = cal.Repeats ? 1 : 0;
                        break;
                    case iOSNotificationTriggerType.Location:
                        var loc = notification.LocationTrigger;
                        native.latitude = loc.Latitude;
                        native.longitude = loc.Longitude;
                        native.radius = loc.Radius;
                        native.notifyOnEntry = loc.NotifyOnEntry ? 1 : 0;
                        native.notifyOnExit = loc.NotifyOnExit ? 1 : 0;
                        native.repeats = loc.Repeats ? 1 : 0;
                        break;
                }

                if (notification.UserInfo != null && notification.UserInfo.Count > 0)
                {
                    int uCount = notification.UserInfo.Count;
                    IntPtr keysBuf = AllocMem(IntPtr.Size * uCount, allocated);
                    IntPtr valsBuf = AllocMem(IntPtr.Size * uCount, allocated);
                    int idx = 0;
                    foreach (var kv in notification.UserInfo)
                    {
                        Marshal.WriteIntPtr(keysBuf, idx * IntPtr.Size, AllocUtf8(kv.Key ?? string.Empty, allocated));
                        Marshal.WriteIntPtr(valsBuf, idx * IntPtr.Size, AllocUtf8(kv.Value ?? string.Empty, allocated));
                        idx++;
                    }
                    native.userInfoKeys = keysBuf;
                    native.userInfoValues = valsBuf;
                    native.userInfoCount = uCount;
                }

                if (notification.Attachments != null && notification.Attachments.Count > 0)
                {
                    int aCount = notification.Attachments.Count;
                    IntPtr idsBuf = AllocMem(IntPtr.Size * aCount, allocated);
                    IntPtr urlsBuf = AllocMem(IntPtr.Size * aCount, allocated);
                    for (int i = 0; i < aCount; i++)
                    {
                        var att = notification.Attachments[i];
                        Marshal.WriteIntPtr(idsBuf, i * IntPtr.Size, AllocUtf8(att.Id ?? string.Empty, allocated));
                        Marshal.WriteIntPtr(urlsBuf, i * IntPtr.Size, AllocUtf8(att.Url ?? string.Empty, allocated));
                    }
                    native.attachmentIds = idsBuf;
                    native.attachmentUrls = urlsBuf;
                    native.attachmentCount = aCount;
                }

                _UnboundNotificationSchedule(ref native);
            }
            finally
            {
                FreeAll(allocated);
            }
        }

        internal static iOSNotification[] GetScheduledNotifications()
        {
            IntPtr listPtr = _UnboundNotificationGetScheduled(out int count);
            return MarshalNotificationListAndFree(listPtr, count);
        }

        internal static iOSNotification[] GetDeliveredNotifications()
        {
            IntPtr listPtr = _UnboundNotificationGetDelivered(out int count);
            return MarshalNotificationListAndFree(listPtr, count);
        }

        internal static void RemoveScheduledNotification(string identifier)
        {
            if (identifier != null)
                _UnboundNotificationRemoveScheduled(identifier);
        }

        internal static void RemoveAllScheduledNotifications()
        {
            _UnboundNotificationRemoveAllScheduled();
        }

        internal static void RemoveDeliveredNotification(string identifier)
        {
            if (identifier != null)
                _UnboundNotificationRemoveDelivered(identifier);
        }

        internal static void RemoveAllDeliveredNotifications()
        {
            _UnboundNotificationRemoveAllDelivered();
        }

        internal static void OpenNotificationSettings()
        {
            _UnboundNotificationOpenSettings();
        }

        internal static void SetNotificationCategories(IEnumerable<iOSNotificationCategory> categories)
        {
            EnsureCallbacksRegistered();
            var catList = new List<iOSNotificationCategory>();
            foreach (var c in categories)
            {
                if (c != null)
                    catList.Add(c);
            }

            if (catList.Count == 0)
            {
                _UnboundNotificationSetCategories(IntPtr.Zero, 0);
                return;
            }

            var allocated = new List<IntPtr>(catList.Count * 8);
            try
            {
                int catSize = Marshal.SizeOf<NativeCategoryData>();
                int actSize = Marshal.SizeOf<NativeActionData>();
                IntPtr catBuf = AllocMem(catSize * catList.Count, allocated);

                for (int i = 0; i < catList.Count; i++)
                {
                    var cat = catList[i];
                    var actions = cat.Actions;
                    var intents = cat.IntentIdentifiers;

                    IntPtr actionsPtr = IntPtr.Zero;
                    if (actions.Length > 0)
                    {
                        actionsPtr = AllocMem(actSize * actions.Length, allocated);
                        for (int a = 0; a < actions.Length; a++)
                        {
                            var act = actions[a];
                            var textAct = act as iOSTextInputNotificationAction;
                            var nativeAct = new NativeActionData
                            {
                                id = AllocUtf8(act.Id ?? string.Empty, allocated),
                                title = AllocUtf8(act.Title ?? string.Empty, allocated),
                                options = (int)act.Options,
                                systemImageName = act.SystemImageName != null ? AllocUtf8(act.SystemImageName, allocated) : IntPtr.Zero,
                                templateImageName = act.TemplateImageName != null ? AllocUtf8(act.TemplateImageName, allocated) : IntPtr.Zero,
                                isTextInput = textAct != null ? 1 : 0,
                                textInputButtonTitle = textAct?.TextInputButtonTitle != null ? AllocUtf8(textAct.TextInputButtonTitle, allocated) : IntPtr.Zero,
                                textInputPlaceholder = textAct?.TextInputPlaceholder != null ? AllocUtf8(textAct.TextInputPlaceholder, allocated) : IntPtr.Zero,
                            };
                            Marshal.StructureToPtr(nativeAct, IntPtr.Add(actionsPtr, a * actSize), false);
                        }
                    }

                    IntPtr intentsPtr = IntPtr.Zero;
                    if (intents.Length > 0)
                    {
                        intentsPtr = AllocMem(IntPtr.Size * intents.Length, allocated);
                        for (int j = 0; j < intents.Length; j++)
                        {
                            Marshal.WriteIntPtr(intentsPtr, j * IntPtr.Size, AllocUtf8(intents[j] ?? string.Empty, allocated));
                        }
                    }

                    var nativeCat = new NativeCategoryData
                    {
                        id = AllocUtf8(cat.Id ?? string.Empty, allocated),
                        options = (int)cat.Options,
                        hiddenPreviewsBodyPlaceholder = cat.HiddenPreviewsBodyPlaceholder != null ? AllocUtf8(cat.HiddenPreviewsBodyPlaceholder, allocated) : IntPtr.Zero,
                        summaryFormat = cat.SummaryFormat != null ? AllocUtf8(cat.SummaryFormat, allocated) : IntPtr.Zero,
                        actions = actionsPtr,
                        actionCount = actions.Length,
                        intentIdentifiers = intentsPtr,
                        intentCount = intents.Length,
                    };
                    Marshal.StructureToPtr(nativeCat, IntPtr.Add(catBuf, i * catSize), false);
                }

                _UnboundNotificationSetCategories(catBuf, catList.Count);
            }
            finally
            {
                FreeAll(allocated);
            }
        }

        internal static void QueryLastResponded(out iOSNotification notification, out string actionId, out string userText)
        {
            EnsureCallbacksRegistered();
            IntPtr actionPtr = IntPtr.Zero;
            IntPtr textPtr = IntPtr.Zero;
            IntPtr notifPtr = _UnboundNotificationGetLastResponded(out actionPtr, out textPtr);
            try
            {
                actionId = actionPtr != IntPtr.Zero ? Marshal.PtrToStringUTF8(actionPtr) : null;
                userText = textPtr != IntPtr.Zero ? Marshal.PtrToStringUTF8(textPtr) : null;
                if (notifPtr != IntPtr.Zero)
                {
                    var native = Marshal.PtrToStructure<NativeNotificationData>(notifPtr);
                    notification = FromNativeNotification(ref native);
                }
                else
                {
                    notification = null;
                }
            }
            finally
            {
                if (notifPtr != IntPtr.Zero)
                    _UnboundNotificationFreeNotificationList(notifPtr, 1);
                if (actionPtr != IntPtr.Zero)
                    _UnboundNotificationFreeString(actionPtr);
                if (textPtr != IntPtr.Zero)
                    _UnboundNotificationFreeString(textPtr);
            }
        }

        private static iOSNotification[] MarshalNotificationListAndFree(IntPtr listPtr, int count)
        {
            if (listPtr == IntPtr.Zero || count <= 0)
                return Array.Empty<iOSNotification>();

            try
            {
                int stride = Marshal.SizeOf<NativeNotificationData>();
                var result = new iOSNotification[count];
                for (int i = 0; i < count; i++)
                {
                    var native = Marshal.PtrToStructure<NativeNotificationData>(IntPtr.Add(listPtr, i * stride));
                    result[i] = FromNativeNotification(ref native);
                }
                return result;
            }
            finally
            {
                _UnboundNotificationFreeNotificationList(listPtr, count);
            }
        }

        private static iOSNotification FromNativeNotification(ref NativeNotificationData native)
        {
            string id = native.identifier != IntPtr.Zero ? Marshal.PtrToStringUTF8(native.identifier) : string.Empty;
            var notif = new iOSNotification(id)
            {
                Title = native.title != IntPtr.Zero ? Marshal.PtrToStringUTF8(native.title) : string.Empty,
                Body = native.body != IntPtr.Zero ? Marshal.PtrToStringUTF8(native.body) : string.Empty,
                Subtitle = native.subtitle != IntPtr.Zero ? Marshal.PtrToStringUTF8(native.subtitle) : string.Empty,
                Badge = native.badge,
                CategoryIdentifier = native.categoryIdentifier != IntPtr.Zero ? Marshal.PtrToStringUTF8(native.categoryIdentifier) : string.Empty,
                ThreadIdentifier = native.threadIdentifier != IntPtr.Zero ? Marshal.PtrToStringUTF8(native.threadIdentifier) : string.Empty,
                Data = native.data != IntPtr.Zero ? Marshal.PtrToStringUTF8(native.data) : string.Empty,
                ShowInForeground = native.showInForeground != 0,
                ForegroundPresentationOption = (PresentationOption)native.foregroundPresentationOptions,
                SoundType = (NotificationSoundType)native.soundType,
                SoundName = native.soundName != IntPtr.Zero ? Marshal.PtrToStringUTF8(native.soundName) : null,
                SoundVolume = native.hasSoundVolume != 0 ? native.soundVolume : (float?)null,
                InterruptionLevel = (NotificationInterruptionLevel)native.interruptionLevel,
                RelevanceScore = native.relevanceScore,
            };

            if (native.userInfoCount > 0 && native.userInfoKeys != IntPtr.Zero && native.userInfoValues != IntPtr.Zero)
            {
                for (int i = 0; i < native.userInfoCount; i++)
                {
                    IntPtr kp = Marshal.ReadIntPtr(native.userInfoKeys, i * IntPtr.Size);
                    IntPtr vp = Marshal.ReadIntPtr(native.userInfoValues, i * IntPtr.Size);
                    string k = kp != IntPtr.Zero ? Marshal.PtrToStringUTF8(kp) : null;
                    string v = vp != IntPtr.Zero ? Marshal.PtrToStringUTF8(vp) : string.Empty;
                    if (!string.IsNullOrEmpty(k) &&
                        !string.Equals(k, "showInForeground", StringComparison.Ordinal) &&
                        !string.Equals(k, "showInForegroundPresentationOptions", StringComparison.Ordinal) &&
                        !string.Equals(k, "data", StringComparison.Ordinal))
                    {
                        notif.UserInfo[k] = v;
                    }
                }
            }

            if (native.attachmentCount > 0 && native.attachmentIds != IntPtr.Zero && native.attachmentUrls != IntPtr.Zero)
            {
                var atts = new List<iOSNotificationAttachment>(native.attachmentCount);
                for (int i = 0; i < native.attachmentCount; i++)
                {
                    IntPtr idp = Marshal.ReadIntPtr(native.attachmentIds, i * IntPtr.Size);
                    IntPtr urlp = Marshal.ReadIntPtr(native.attachmentUrls, i * IntPtr.Size);
                    atts.Add(new iOSNotificationAttachment
                    {
                        Id = idp != IntPtr.Zero ? Marshal.PtrToStringUTF8(idp) : string.Empty,
                        Url = urlp != IntPtr.Zero ? Marshal.PtrToStringUTF8(urlp) : string.Empty,
                    });
                }
                notif.Attachments = atts;
            }

            switch ((iOSNotificationTriggerType)native.triggerType)
            {
                case iOSNotificationTriggerType.TimeInterval:
                    if (native.timeIntervalSeconds > 0)
                    {
                        notif.Trigger = new iOSNotificationTimeIntervalTrigger
                        {
                            TimeInterval = TimeSpan.FromSeconds(native.timeIntervalSeconds),
                            Repeats = native.repeats != 0 && native.timeIntervalSeconds >= 60,
                        };
                    }
                    break;
                case iOSNotificationTriggerType.Calendar:
                    notif.Trigger = new iOSNotificationCalendarTrigger
                    {
                        Year = native.year >= 0 ? native.year : (int?)null,
                        Month = native.month >= 0 ? native.month : (int?)null,
                        Day = native.day >= 0 ? native.day : (int?)null,
                        Hour = native.hour >= 0 ? native.hour : (int?)null,
                        Minute = native.minute >= 0 ? native.minute : (int?)null,
                        Second = native.second >= 0 ? native.second : (int?)null,
                        UtcTime = native.utcTime != 0,
                        Repeats = native.repeats != 0,
                    };
                    break;
                case iOSNotificationTriggerType.Location:
                    notif.Trigger = new iOSNotificationLocationTrigger
                    {
                        Latitude = native.latitude,
                        Longitude = native.longitude,
                        Radius = native.radius,
                        NotifyOnEntry = native.notifyOnEntry != 0,
                        NotifyOnExit = native.notifyOnExit != 0,
                        Repeats = native.repeats != 0,
                    };
                    break;
                case iOSNotificationTriggerType.Push:
                    notif.Trigger = default(iOSNotificationPushTrigger);
                    break;
            }

            return notif;
        }

        private static IntPtr AllocUtf8(string value, List<IntPtr> tracked)
        {
            IntPtr ptr = Marshal.StringToCoTaskMemUTF8(value ?? string.Empty);
            if (ptr != IntPtr.Zero)
                tracked.Add(ptr);
            return ptr;
        }

        private static IntPtr AllocMem(int bytes, List<IntPtr> tracked)
        {
            IntPtr ptr = Marshal.AllocCoTaskMem(bytes);
            if (ptr != IntPtr.Zero)
                tracked.Add(ptr);
            return ptr;
        }

        private static void FreeAll(List<IntPtr> tracked)
        {
            for (int i = tracked.Count - 1; i >= 0; i--)
            {
                if (tracked[i] != IntPtr.Zero)
                    Marshal.FreeCoTaskMem(tracked[i]);
            }
            tracked.Clear();
        }
#endif
    }
}
