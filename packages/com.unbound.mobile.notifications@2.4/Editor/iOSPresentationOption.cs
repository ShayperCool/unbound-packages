// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;

namespace Unity.Notifications
{
    [Flags]
    internal enum iOSPresentationOption
    {
        None = 0,
        Badge = 1,
        Sound = 2,
        Alert = 4,
        List = 8,
        Banner = 16,
    }
}
