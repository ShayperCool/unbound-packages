// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using UnityEngine;

namespace Unity.Notifications.Android
{
    public enum NotificationStyle
    {
        None = 0,
        BigPictureStyle = 1,
        BigTextStyle = 2,
    }

    public enum GroupAlertBehaviours
    {
        GroupAlertAll = 0,
        GroupAlertSummary = 1,
        GroupAlertChildren = 2,
    }

    public struct BigPictureStyle
    {
        public string LargeIcon { get; set; }
        public string Picture { get; set; }
        public string ContentTitle { get; set; }
        public string ContentDescription { get; set; }
        public string SummaryText { get; set; }
        public bool ShowWhenCollapsed { get; set; }
    }

    public struct AndroidNotification
    {
        private static readonly DateTime s_UnsetTimestamp = new DateTime(1969, 12, 31, 23, 59, 59, 999, DateTimeKind.Utc);
        private const long k_UnsetRepeatTicks = -TimeSpan.TicksPerMillisecond;

        private long m_RepeatIntervalTicks;
        private Color m_Color;
        private DateTime m_CustomTimestamp;
        private bool m_HideInForeground;
        private BigPictureStyle? m_BigPicture;

        public string Title { get; set; }
        public string Text { get; set; }
        public string SmallIcon { get; set; }
        public DateTime FireTime { get; set; }

        public TimeSpan? RepeatInterval
        {
            get => TimeSpan.FromTicks(m_RepeatIntervalTicks);
            set => m_RepeatIntervalTicks = value.HasValue ? value.Value.Ticks : k_UnsetRepeatTicks;
        }

        public NotificationStyle Style { get; set; }

        public Color? Color
        {
            get => m_Color;
            set => m_Color = value ?? UnityEngine.Color.clear;
        }

        public int Number { get; set; }
        public bool ShouldAutoCancel { get; set; }
        public string LargeIcon { get; set; }
        public bool UsesStopwatch { get; set; }
        public string Group { get; set; }
        public bool GroupSummary { get; set; }
        public GroupAlertBehaviours GroupAlertBehaviour { get; set; }
        public string SortKey { get; set; }
        public string IntentData { get; set; }
        public bool ShowTimestamp { get; set; }

        public DateTime CustomTimestamp
        {
            get => m_CustomTimestamp;
            set => m_CustomTimestamp = value;
        }

        public bool ShowInForeground
        {
            get => !m_HideInForeground;
            set => m_HideInForeground = !value;
        }

        public BigPictureStyle? BigPicture
        {
            get => m_BigPicture;
            set
            {
                m_BigPicture = value;
                if (value.HasValue)
                {
                    if (Style == NotificationStyle.None)
                        Style = NotificationStyle.BigPictureStyle;
                }
                else
                {
                    if (Style == NotificationStyle.BigPictureStyle)
                        Style = NotificationStyle.None;
                }
            }
        }

        public AndroidNotification(string title, string text, DateTime fireTime)
        {
            Title = title;
            Text = text;
            FireTime = fireTime;
            SmallIcon = string.Empty;
            LargeIcon = string.Empty;
            Group = string.Empty;
            SortKey = string.Empty;
            IntentData = string.Empty;
            Number = -1;
            ShouldAutoCancel = false;
            UsesStopwatch = false;
            GroupSummary = false;
            GroupAlertBehaviour = GroupAlertBehaviours.GroupAlertAll;
            ShowTimestamp = false;
            Style = NotificationStyle.None;
            m_RepeatIntervalTicks = k_UnsetRepeatTicks;
            m_Color = UnityEngine.Color.clear;
            m_CustomTimestamp = s_UnsetTimestamp;
            m_HideInForeground = false;
            m_BigPicture = null;
        }

        public AndroidNotification(string title, string text, DateTime fireTime, TimeSpan repeatInterval)
            : this(title, text, fireTime)
        {
            m_RepeatIntervalTicks = repeatInterval.Ticks;
        }

        public AndroidNotification(string title, string text, DateTime fireTime, TimeSpan repeatInterval, string smallIcon)
            : this(title, text, fireTime, repeatInterval)
        {
            SmallIcon = smallIcon;
        }
    }
}
