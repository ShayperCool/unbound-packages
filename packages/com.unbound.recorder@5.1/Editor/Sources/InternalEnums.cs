// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;

namespace UnityEditor.Recorder
{
    public enum FrameRatePlayback
    {
        Constant = 0,
        Variable = 1
    }

    public enum RecordMode
    {
        Manual = 0,
        SingleFrame = 1,
        FrameInterval = 2,
        TimeInterval = 3
    }

    [Flags]
    public enum ImageSource
    {
        ActiveCamera = 1,
        MainCamera = 2,
        TaggedCamera = 4
    }

    internal enum FrameRateType
    {
        FR_23 = 0,
        FR_24 = 1,
        FR_25 = 2,
        FR_29 = 3,
        FR_30 = 4,
        FR_50 = 5,
        FR_59 = 6,
        FR_60 = 7,
        FR_CUSTOM = 8
    }

    internal enum ImageHeight
    {
        Window = 0,
        x240p_240 = 240,
        x480p_480 = 480,
        x720p_HD = 720,
        x1080p_FHD = 1080,
        x1440p_QHD = 1440,
        x2160p_4K = 2160,
        x2880p_5K = 2880,
        x4320p_8K = 4320,
        Custom = int.MaxValue
    }

    internal enum ImageAspect
    {
        Custom = 0,
        a16x9 = 1,
        a16x10 = 2,
        a19x10 = 3,
        a5x4 = 4,
        a4x3 = 5,
        a3x2 = 6,
        a1x1 = 7
    }

    internal static class FrameRateUtility
    {
        public static float ToFloat(FrameRateType type, float customValue)
        {
            switch (type)
            {
                case FrameRateType.FR_23: return 24000.0f / 1001.0f;
                case FrameRateType.FR_24: return 24.0f;
                case FrameRateType.FR_25: return 25.0f;
                case FrameRateType.FR_29: return 30000.0f / 1001.0f;
                case FrameRateType.FR_30: return 30.0f;
                case FrameRateType.FR_50: return 50.0f;
                case FrameRateType.FR_59: return 60000.0f / 1001.0f;
                case FrameRateType.FR_60: return 60.0f;
                default: return customValue > 0.0f ? customValue : 30.0f;
            }
        }
    }
}
