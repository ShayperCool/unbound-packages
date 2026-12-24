// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatCallbacks : IPostprocessBuildWithReport
    {
        internal const string kAutoShowLogcatPrefKey = "AutoShowLogcatDuringBuildRun";

        internal static bool ShowDuringBuildRun
        {
            get => EditorPrefs.GetBool(kAutoShowLogcatPrefKey, true);
            set => EditorPrefs.SetBool(kAutoShowLogcatPrefKey, value);
        }

        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
#if !(UNITY_6000_1_OR_NEWER && UNITY_ANDROID)
            if (report == null)
                return;

            if (report.summary.platform != BuildTarget.Android)
                return;

            if ((report.summary.options & BuildOptions.AutoRunPlayer) == 0)
                return;

            if (!ShowDuringBuildRun || !AndroidBridge.AndroidExtensionsInstalled)
                return;

            var window = AndroidLogcatConsoleWindow.ShowWindowAndGetInstance();
            window.SetAutoSelect(string.Empty, string.Empty);
#endif
        }
    }

#if UNITY_6000_1_OR_NEWER && UNITY_ANDROID
    internal class AndroidLogcatRunCallbacks : IPostprocessLaunch
    {
        public int callbackOrder => 0;

        public void OnPostprocessLaunch(LaunchReport report)
        {
            if (report == null || !report.succeeded)
                return;

            if (!AndroidLogcatCallbacks.ShowDuringBuildRun || !AndroidBridge.AndroidExtensionsInstalled)
                return;

            var window = AndroidLogcatConsoleWindow.ShowWindowAndGetInstance();
            window.SetAutoSelect(report.deviceId ?? string.Empty, report.packageName ?? string.Empty);
        }
    }
#endif
}
