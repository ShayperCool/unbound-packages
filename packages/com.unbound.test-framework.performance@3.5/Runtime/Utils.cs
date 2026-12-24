// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using Unity.PerformanceTesting.Exceptions;

namespace Unity.PerformanceTesting.Runtime
{
    internal static class Utils
    {
        public static double ConvertSample(SampleUnit from, SampleUnit to, double sample)
        {
            if (from == SampleUnit.Undefined || to == SampleUnit.Undefined)
                throw new PerformanceTestException($"Cannot convert sample between units '{from}' and '{to}'.");

            if (from == to)
                return sample;

            bool fromIsTime = IsTimeUnit(from);
            bool toIsTime = IsTimeUnit(to);
            if (fromIsTime != toIsTime)
                throw new PerformanceTestException($"Cannot convert between incompatible sample units '{from}' and '{to}'.");

            double fromScale = GetUnitScale(from);
            double toScale = GetUnitScale(to);
            return sample * (fromScale / toScale);
        }

        public static string GetShortUnitName(SampleUnit unit)
        {
            switch (unit)
            {
                case SampleUnit.Nanosecond: return "ns";
                case SampleUnit.Microsecond: return "\u03bcs";
                case SampleUnit.Millisecond: return "ms";
                case SampleUnit.Second: return "s";
                case SampleUnit.Byte: return "b";
                case SampleUnit.Kilobyte: return "kb";
                case SampleUnit.Megabyte: return "mb";
                case SampleUnit.Gigabyte: return "gb";
                default: return string.Empty;
            }
        }

        public static string GetPluralUnitName(SampleUnit unit)
        {
            switch (unit)
            {
                case SampleUnit.Nanosecond: return "Nanoseconds";
                case SampleUnit.Microsecond: return "Microseconds";
                case SampleUnit.Millisecond: return "Milliseconds";
                case SampleUnit.Second: return "Seconds";
                case SampleUnit.Byte: return "Bytes";
                case SampleUnit.Kilobyte: return "Kilobytes";
                case SampleUnit.Megabyte: return "Megabytes";
                case SampleUnit.Gigabyte: return "Gigabytes";
                default: return "Undefineds";
            }
        }

        private static bool IsTimeUnit(SampleUnit unit)
        {
            return unit == SampleUnit.Nanosecond
                || unit == SampleUnit.Microsecond
                || unit == SampleUnit.Millisecond
                || unit == SampleUnit.Second;
        }

        private static double GetUnitScale(SampleUnit unit)
        {
            switch (unit)
            {
                case SampleUnit.Nanosecond: return 1.0;
                case SampleUnit.Microsecond: return 1_000.0;
                case SampleUnit.Millisecond: return 1_000_000.0;
                case SampleUnit.Second: return 1_000_000_000.0;
                case SampleUnit.Byte: return 1.0;
                case SampleUnit.Kilobyte: return 1_000.0;
                case SampleUnit.Megabyte: return 1_000_000.0;
                case SampleUnit.Gigabyte: return 1_000_000_000.0;
                default:
                    throw new PerformanceTestException($"Unsupported SampleUnit '{unit}'.");
            }
        }
    }
}
