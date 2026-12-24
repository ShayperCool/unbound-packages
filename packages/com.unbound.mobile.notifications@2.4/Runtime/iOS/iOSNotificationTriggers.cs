// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using UnityEngine;

namespace Unity.Notifications.iOS
{
    public enum iOSNotificationTriggerType
    {
        TimeInterval = 0,
        Calendar = 10,
        Location = 20,
        Push = 3,
        Unknown = -1,
    }

    public interface iOSNotificationTrigger
    {
        iOSNotificationTriggerType Type { get; }
    }

    public struct iOSNotificationTimeIntervalTrigger : iOSNotificationTrigger
    {
        private int m_TimeIntervalSeconds;

        public iOSNotificationTriggerType Type => iOSNotificationTriggerType.TimeInterval;

        public TimeSpan TimeInterval
        {
            get => TimeSpan.FromSeconds(m_TimeIntervalSeconds);
            set
            {
                int seconds = (int)value.TotalSeconds;
                if (seconds <= 0)
                    throw new ArgumentException("Time interval must be greater than 0.");
                m_TimeIntervalSeconds = seconds;
            }
        }

        public bool Repeats { get; set; }

        internal int TimeIntervalSeconds => m_TimeIntervalSeconds;
    }

    public struct iOSNotificationCalendarTrigger : iOSNotificationTrigger
    {
        public iOSNotificationTriggerType Type => iOSNotificationTriggerType.Calendar;

        public int? Year { get; set; }
        public int? Month { get; set; }
        public int? Day { get; set; }
        public int? Hour { get; set; }
        public int? Minute { get; set; }
        public int? Second { get; set; }
        public bool UtcTime { get; set; }
        public bool Repeats { get; set; }

        public iOSNotificationCalendarTrigger ToUtc()
        {
            if (UtcTime)
                return this;

            DateTime reference = DateTime.Now;
            int y = Year ?? reference.Year;
            int m = Month ?? reference.Month;
            int maxDay = DateTime.DaysInMonth(Math.Clamp(y, 1, 9999), Math.Clamp(m, 1, 12));
            int d = Math.Clamp(Day ?? reference.Day, 1, maxDay);
            int h = Math.Clamp(Hour ?? 0, 0, 23);
            int min = Math.Clamp(Minute ?? 0, 0, 59);
            int sec = Math.Clamp(Second ?? 0, 0, 59);

            DateTime localDt = new DateTime(Math.Clamp(y, 1, 9999), Math.Clamp(m, 1, 12), d, h, min, sec, DateTimeKind.Local);
            DateTime utcDt = localDt.ToUniversalTime();

            return new iOSNotificationCalendarTrigger
            {
                Year = Year.HasValue ? utcDt.Year : (int?)null,
                Month = Month.HasValue ? utcDt.Month : (int?)null,
                Day = Day.HasValue ? utcDt.Day : (int?)null,
                Hour = Hour.HasValue ? utcDt.Hour : (int?)null,
                Minute = Minute.HasValue ? utcDt.Minute : (int?)null,
                Second = Second.HasValue ? utcDt.Second : (int?)null,
                UtcTime = true,
                Repeats = Repeats,
            };
        }

        public iOSNotificationCalendarTrigger ToLocal()
        {
            if (!UtcTime)
                return this;

            DateTime reference = DateTime.UtcNow;
            int y = Year ?? reference.Year;
            int m = Month ?? reference.Month;
            int maxDay = DateTime.DaysInMonth(Math.Clamp(y, 1, 9999), Math.Clamp(m, 1, 12));
            int d = Math.Clamp(Day ?? reference.Day, 1, maxDay);
            int h = Math.Clamp(Hour ?? 0, 0, 23);
            int min = Math.Clamp(Minute ?? 0, 0, 59);
            int sec = Math.Clamp(Second ?? 0, 0, 59);

            DateTime utcDt = new DateTime(Math.Clamp(y, 1, 9999), Math.Clamp(m, 1, 12), d, h, min, sec, DateTimeKind.Utc);
            DateTime localDt = utcDt.ToLocalTime();

            return new iOSNotificationCalendarTrigger
            {
                Year = Year.HasValue ? localDt.Year : (int?)null,
                Month = Month.HasValue ? localDt.Month : (int?)null,
                Day = Day.HasValue ? localDt.Day : (int?)null,
                Hour = Hour.HasValue ? localDt.Hour : (int?)null,
                Minute = Minute.HasValue ? localDt.Minute : (int?)null,
                Second = Second.HasValue ? localDt.Second : (int?)null,
                UtcTime = false,
                Repeats = Repeats,
            };
        }
    }

    public struct iOSNotificationLocationTrigger : iOSNotificationTrigger
    {
        public iOSNotificationTriggerType Type => iOSNotificationTriggerType.Location;

        [Obsolete("Use Latitude and Longitude", false)]
        public Vector2 Center
        {
            get => new Vector2((float)Latitude, (float)Longitude);
            set
            {
                Latitude = value.x;
                Longitude = value.y;
            }
        }

        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public float Radius { get; set; }
        public bool NotifyOnEntry { get; set; }
        public bool NotifyOnExit { get; set; }
        public bool Repeats { get; set; }
    }

    public struct iOSNotificationPushTrigger : iOSNotificationTrigger
    {
        public iOSNotificationTriggerType Type => iOSNotificationTriggerType.Push;
    }
}
