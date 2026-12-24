// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Globalization;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#else
using Unity.Notifications.iOS;
#endif

namespace Unity.Notifications
{
    public struct Notification
    {
        private string m_Title;
        private string m_Text;
        private int m_Badge;
        private string m_Data;
        private string m_Group;
        private bool m_IsGroupSummary;

        public int? Identifier { get; set; }

        public string Title
        {
            get => m_Title;
            set => m_Title = value;
        }

        public string Text
        {
            get => m_Text;
            set => m_Text = value;
        }

        public int Badge
        {
            get => m_Badge;
            set => m_Badge = value;
        }

        public string Data
        {
            get => m_Data;
            set => m_Data = value;
        }

        public string Group
        {
            get => m_Group;
            set => m_Group = value;
        }

        public bool IsGroupSummary
        {
            get => m_IsGroupSummary;
            set => m_IsGroupSummary = value;
        }

        public bool ShowInForeground { get; set; }

#if UNITY_ANDROID
        public static explicit operator AndroidNotification(Notification n)
        {
            var android = new AndroidNotification(n.Title, n.Text, default)
            {
                Number = n.Badge,
                IntentData = n.Data,
                Group = n.Group,
                GroupSummary = n.IsGroupSummary,
                ShowInForeground = n.ShowInForeground,
            };
            return android;
        }

        internal static Notification FromAndroid(AndroidNotificationIntentData data)
        {
            if (data == null)
                return default;
            var android = data.Notification;
            return new Notification
            {
                Identifier = data.Id,
                Title = android.Title,
                Text = android.Text,
                Badge = android.Number,
                Data = android.IntentData,
                Group = android.Group,
                IsGroupSummary = android.GroupSummary,
                ShowInForeground = android.ShowInForeground,
            };
        }
#else
        public static explicit operator iOSNotification(Notification n)
        {
            iOSNotification ios = n.Identifier.HasValue
                ? new iOSNotification(n.Identifier.Value.ToString(CultureInfo.InvariantCulture))
                : new iOSNotification();

            ios.Title = n.Title ?? string.Empty;
            ios.Body = n.Text ?? string.Empty;
            ios.Badge = n.Badge;
            ios.Data = n.Data ?? string.Empty;
            ios.ThreadIdentifier = n.Group ?? string.Empty;
            ios.ShowInForeground = n.ShowInForeground;
            return ios;
        }

        internal static Notification FromiOS(iOSNotification ios)
        {
            if (ios == null)
                return default;
            int? parsedId = int.TryParse(ios.Identifier, NumberStyles.Integer, CultureInfo.InvariantCulture, out int idVal)
                ? idVal
                : (int?)null;

            return new Notification
            {
                Identifier = parsedId,
                Title = ios.Title,
                Text = ios.Body,
                Badge = ios.Badge,
                Data = ios.Data,
                Group = ios.ThreadIdentifier,
                IsGroupSummary = false,
                ShowInForeground = ios.ShowInForeground,
            };
        }
#endif
    }
}
