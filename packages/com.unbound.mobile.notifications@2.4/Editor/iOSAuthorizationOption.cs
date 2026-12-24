// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;

namespace Unity.Notifications
{
    [Flags]
    internal enum iOSAuthorizationOption
    {
        Badge = 1,
        Sound = 2,
        Alert = 4,
        CarPlay = 8,
        CriticalAlert = 16,
        ProvidesAppNotificationSettings = 32,
        Provisional = 64,
    }
}
