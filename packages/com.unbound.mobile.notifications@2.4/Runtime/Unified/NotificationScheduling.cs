// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#else
using Unity.Notifications.iOS;
#endif

namespace Unity.Notifications
{
    public enum NotificationRepeatInterval
    {
        OneTime = 0,
        Daily = 1,
    }

    public interface NotificationSchedule
    {
#if UNITY_ANDROID
        internal void Schedule(ref AndroidNotification notification);
#else
        internal void Schedule(ref iOSNotification notification);
#endif
    }

    public struct NotificationDateTimeSchedule : NotificationSchedule
    {
        public DateTime FireTime { get; set; }
        public NotificationRepeatInterval RepeatInterval { get; set; }

        public NotificationDateTimeSchedule(
            DateTime fireTime,
            NotificationRepeatInterval repeatInterval = NotificationRepeatInterval.OneTime)
        {
            FireTime = fireTime;
            RepeatInterval = repeatInterval;
        }

#if UNITY_ANDROID
        void NotificationSchedule.Schedule(ref AndroidNotification notification)
        {
            notification.FireTime = FireTime;
            notification.RepeatInterval = RepeatInterval == NotificationRepeatInterval.Daily
                ? TimeSpan.FromDays(1)
                : (TimeSpan?)null;
        }
#else
        void NotificationSchedule.Schedule(ref iOSNotification notification)
        {
            if (notification == null)
                return;

            bool isUtc = FireTime.Kind == DateTimeKind.Utc;
            var trigger = new iOSNotificationCalendarTrigger
            {
                Hour = FireTime.Hour,
                Minute = FireTime.Minute,
                Second = FireTime.Second,
                UtcTime = isUtc,
                Repeats = RepeatInterval == NotificationRepeatInterval.Daily,
            };

            if (RepeatInterval == NotificationRepeatInterval.OneTime)
            {
                trigger.Year = FireTime.Year;
                trigger.Month = FireTime.Month;
                trigger.Day = FireTime.Day;
            }

            notification.Trigger = trigger;
        }
#endif
    }

    public struct NotificationIntervalSchedule : NotificationSchedule
    {
        public TimeSpan Interval { get; set; }
        public bool Repeats { get; set; }

        public NotificationIntervalSchedule(TimeSpan interval, bool repeats = false)
        {
            Interval = interval;
            Repeats = repeats;
        }

#if UNITY_ANDROID
        void NotificationSchedule.Schedule(ref AndroidNotification notification)
        {
            notification.FireTime = DateTime.Now + Interval;
            notification.RepeatInterval = Repeats ? Interval : (TimeSpan?)null;
        }
#else
        void NotificationSchedule.Schedule(ref iOSNotification notification)
        {
            if (notification == null)
                return;

            notification.Trigger = new iOSNotificationTimeIntervalTrigger
            {
                TimeInterval = Interval,
                Repeats = Repeats,
            };
        }
#endif
    }
}
