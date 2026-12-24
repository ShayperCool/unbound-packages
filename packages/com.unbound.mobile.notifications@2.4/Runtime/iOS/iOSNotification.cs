// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

namespace Unity.Notifications.iOS
{
    public enum NotificationSoundType
    {
        Default = 0,
        Critical = 1,
        Ringtone = 2,
        None = 4,
    }

    public enum NotificationInterruptionLevel
    {
        Active = 0,
        Critical = 1,
        Passive = 2,
        TimeSensitive = 3,
    }

    [Flags]
    public enum PresentationOption
    {
        None = 0,
        Badge = 1,
        Sound = 2,
        Alert = 4,
        List = 8,
        Banner = 16,
    }

    public class iOSNotification
    {
        private const string k_DataKey = "data";
        private const string k_ShowInForegroundKey = "showInForeground";
        private const string k_PresentationOptionsKey = "showInForegroundPresentationOptions";
        private const PresentationOption k_DefaultPresentation = PresentationOption.Sound | PresentationOption.Alert;

        private static int s_NextIdentifier = 100000;

        private readonly Dictionary<string, string> m_UserInfo;
        private iOSNotificationTriggerType m_TriggerType = iOSNotificationTriggerType.Unknown;
        private iOSNotificationTimeIntervalTrigger m_TimeIntervalTrigger;
        private iOSNotificationCalendarTrigger m_CalendarTrigger;
        private iOSNotificationLocationTrigger m_LocationTrigger;

        public string Identifier { get; set; }
        public string Title { get; set; }
        public string Body { get; set; }
        public string Subtitle { get; set; }
        public int Badge { get; set; }
        public string CategoryIdentifier { get; set; }
        public string ThreadIdentifier { get; set; }
        public NotificationSoundType SoundType { get; set; }
        public string SoundName { get; set; }
        public float? SoundVolume { get; set; }
        public NotificationInterruptionLevel InterruptionLevel { get; set; }
        public double RelevanceScore { get; set; }
        public List<iOSNotificationAttachment> Attachments { get; set; }

        public Dictionary<string, string> UserInfo => m_UserInfo;

        public string Data
        {
            get => m_UserInfo.TryGetValue(k_DataKey, out string val) ? val : null;
            set => m_UserInfo[k_DataKey] = value;
        }

        public bool ShowInForeground
        {
            get => m_UserInfo.TryGetValue(k_ShowInForegroundKey, out string val) &&
                   string.Equals(val, "YES", StringComparison.OrdinalIgnoreCase);
            set => m_UserInfo[k_ShowInForegroundKey] = value ? "YES" : "NO";
        }

        public PresentationOption ForegroundPresentationOption
        {
            get
            {
                if (m_UserInfo.TryGetValue(k_PresentationOptionsKey, out string val) &&
                    int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int raw))
                {
                    return (PresentationOption)raw;
                }
                return PresentationOption.None;
            }
            set => m_UserInfo[k_PresentationOptionsKey] = ((int)value).ToString(CultureInfo.InvariantCulture);
        }

        public iOSNotificationTrigger Trigger
        {
            get
            {
                switch (m_TriggerType)
                {
                    case iOSNotificationTriggerType.TimeInterval:
                        return m_TimeIntervalTrigger;
                    case iOSNotificationTriggerType.Calendar:
                        return m_CalendarTrigger;
                    case iOSNotificationTriggerType.Location:
                        return m_LocationTrigger;
                    case iOSNotificationTriggerType.Push:
                        return default(iOSNotificationPushTrigger);
                    default:
                        throw new Exception("Unknown trigger type " + (int)m_TriggerType);
                }
            }
            set
            {
                if (value == null)
                    throw new NullReferenceException("Notification trigger cannot be null.");

                if (value is iOSNotificationTimeIntervalTrigger ti)
                {
                    if (ti.Repeats && ti.TimeInterval.TotalSeconds < 60.0)
                        throw new ArgumentException("Time interval must be 60 seconds or greater for repeating notifications.");
                    m_TimeIntervalTrigger = ti;
                    m_TriggerType = iOSNotificationTriggerType.TimeInterval;
                }
                else if (value is iOSNotificationCalendarTrigger cal)
                {
                    m_CalendarTrigger = cal;
                    m_TriggerType = iOSNotificationTriggerType.Calendar;
                }
                else if (value is iOSNotificationLocationTrigger loc)
                {
                    m_LocationTrigger = loc;
                    m_TriggerType = iOSNotificationTriggerType.Location;
                }
                else if (value is iOSNotificationPushTrigger)
                {
                    m_TriggerType = iOSNotificationTriggerType.Push;
                }
                else
                {
                    throw new Exception("Unknown trigger type " + (int)value.Type);
                }
            }
        }

        internal iOSNotificationTriggerType TriggerType => m_TriggerType;
        internal iOSNotificationTimeIntervalTrigger TimeIntervalTrigger => m_TimeIntervalTrigger;
        internal iOSNotificationCalendarTrigger CalendarTrigger => m_CalendarTrigger;
        internal iOSNotificationLocationTrigger LocationTrigger => m_LocationTrigger;

        public iOSNotification()
            : this(GenerateIdentifier())
        {
        }

        public iOSNotification(string identifier)
        {
            Identifier = identifier;
            Title = string.Empty;
            Body = string.Empty;
            Subtitle = string.Empty;
            Badge = -1;
            CategoryIdentifier = string.Empty;
            ThreadIdentifier = string.Empty;
            SoundType = NotificationSoundType.Default;
            SoundName = null;
            SoundVolume = null;
            InterruptionLevel = NotificationInterruptionLevel.Active;
            RelevanceScore = 0.0;
            Attachments = null;

            m_UserInfo = new Dictionary<string, string>(3, StringComparer.Ordinal)
            {
                { k_DataKey, string.Empty },
                { k_ShowInForegroundKey, "NO" },
                { k_PresentationOptionsKey, ((int)k_DefaultPresentation).ToString(CultureInfo.InvariantCulture) },
            };
        }

        private static string GenerateIdentifier()
        {
            int next = Interlocked.Increment(ref s_NextIdentifier);
            return next.ToString(CultureInfo.InvariantCulture);
        }
    }
}
