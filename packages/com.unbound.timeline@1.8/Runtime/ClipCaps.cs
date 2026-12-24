// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Timeline
{
    [Flags]
    public enum ClipCaps
    {
        None = 0,
        Looping = 1,
        Extrapolation = 2,
        ClipIn = 4,
        SpeedMultiplier = 8,
        Blending = 16,
        AutoScale = 40,
        All = -1
    }

    [Flags]
    public enum TrackBindingFlags
    {
        None = 0,
        AllowCreateComponent = 1,
        All = 1
    }

    public enum TrackOffset
    {
        ApplyTransformOffsets = 0,
        ApplySceneOffsets = 1,
        Auto = 2
    }

    [Flags]
    public enum MatchTargetFields
    {
        PositionX = 1,
        PositionY = 2,
        PositionZ = 4,
        RotationX = 8,
        RotationY = 16,
        RotationZ = 32
    }

    public enum StandardFrameRates
    {
        Fps24 = 0,
        Fps23_97 = 1,
        Fps25 = 2,
        Fps30 = 3,
        Fps29_97 = 4,
        Fps50 = 5,
        Fps60 = 6,
        Fps59_94 = 7
    }

    [Flags]
    [Serializable]
    public enum NotificationFlags : short
    {
        TriggerInEditMode = 1,
        Retroactive = 2,
        TriggerOnce = 4
    }
}
