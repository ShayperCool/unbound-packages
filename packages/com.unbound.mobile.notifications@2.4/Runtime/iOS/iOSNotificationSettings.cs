// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.InteropServices;

namespace Unity.Notifications.iOS
{
    public enum AlertStyle
    {
        None = 0,
        Banner = 1,
        Alert = 2,
    }

    [Flags]
    public enum AuthorizationOption
    {
        Badge = 1,
        Sound = 2,
        Alert = 4,
        CarPlay = 8,
        CriticalAlert = 16,
        ProvidesAppNotificationSettings = 32,
        Provisional = 64,
    }

    public enum AuthorizationStatus
    {
        NotDetermined = 0,
        Denied = 1,
        Authorized = 2,
        Provisional = 3,
        Ephemeral = 4,
    }

    public enum NotificationSetting
    {
        NotSupported = 0,
        Disabled = 1,
        Enabled = 2,
    }

    public enum ShowPreviewsSetting
    {
        Always = 0,
        WhenAuthenticated = 1,
        Never = 2,
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct iOSNotificationSettings
    {
        internal int authorizationStatus;
        internal int notificationCenterSetting;
        internal int lockScreenSetting;
        internal int carPlaySetting;
        internal int alertSetting;
        internal int badgeSetting;
        internal int soundSetting;
        internal int alertStyle;
        internal int showPreviewsSetting;

        public AuthorizationStatus AuthorizationStatus => (AuthorizationStatus)authorizationStatus;
        public NotificationSetting NotificationCenterSetting => (NotificationSetting)notificationCenterSetting;
        public NotificationSetting LockScreenSetting => (NotificationSetting)lockScreenSetting;
        public NotificationSetting CarPlaySetting => (NotificationSetting)carPlaySetting;
        public NotificationSetting AlertSetting => (NotificationSetting)alertSetting;
        public NotificationSetting BadgeSetting => (NotificationSetting)badgeSetting;
        public NotificationSetting SoundSetting => (NotificationSetting)soundSetting;
        public AlertStyle AlertStyle => (AlertStyle)alertStyle;
        public ShowPreviewsSetting ShowPreviewsSetting => (ShowPreviewsSetting)showPreviewsSetting;
    }
}
