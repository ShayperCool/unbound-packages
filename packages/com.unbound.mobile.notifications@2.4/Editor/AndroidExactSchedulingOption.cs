// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;

namespace Unity.Notifications
{
    [Flags]
    public enum AndroidExactSchedulingOption
    {
        ExactWhenAvailable = 1,
        AddScheduleExactPermission = 2,
        AddUseExactAlarmPermission = 4,
        AddRequestIgnoreBatteryOptimizationsPermission = 8,
    }
}
