// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

namespace Unity.Android.Logcat
{
    /// <summary>
    /// Memory trim level argument for <c>am send-trim-memory</c>.
    /// </summary>
    internal readonly struct AndroidLogcatSendTrimMemoryUsage
    {
        internal static readonly AndroidLogcatSendTrimMemoryUsage Hidden = new AndroidLogcatSendTrimMemoryUsage("HIDDEN");
        internal static readonly AndroidLogcatSendTrimMemoryUsage RunningModerate = new AndroidLogcatSendTrimMemoryUsage("RUNNING_MODERATE");
        internal static readonly AndroidLogcatSendTrimMemoryUsage Background = new AndroidLogcatSendTrimMemoryUsage("BACKGROUND");
        internal static readonly AndroidLogcatSendTrimMemoryUsage RunningLow = new AndroidLogcatSendTrimMemoryUsage("RUNNING_LOW");
        internal static readonly AndroidLogcatSendTrimMemoryUsage Moderate = new AndroidLogcatSendTrimMemoryUsage("MODERATE");
        internal static readonly AndroidLogcatSendTrimMemoryUsage RunningCritical = new AndroidLogcatSendTrimMemoryUsage("RUNNING_CRITICAL");
        internal static readonly AndroidLogcatSendTrimMemoryUsage Complete = new AndroidLogcatSendTrimMemoryUsage("COMPLETE");

        internal static readonly AndroidLogcatSendTrimMemoryUsage[] All =
        {
            Hidden,
            RunningModerate,
            Background,
            RunningLow,
            Moderate,
            RunningCritical,
            Complete
        };

        internal string Value { get; }

        internal AndroidLogcatSendTrimMemoryUsage(string value)
        {
            Value = value ?? string.Empty;
        }

        public override string ToString()
        {
            return Value;
        }
    }
}
