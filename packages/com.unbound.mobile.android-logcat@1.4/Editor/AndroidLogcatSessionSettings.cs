// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using UnityEditor;

namespace Unity.Android.Logcat
{
    internal static class AndroidLogcatSessionSettings
    {
        private const string kShowTagPriorityErrorsKey = "AndroidLogcatSessionSettings.ShowTagPriorityErrors";

        internal static bool ShowTagPriorityErrors
        {
            get => SessionState.GetBool(kShowTagPriorityErrorsKey, true);
            set => SessionState.SetBool(kShowTagPriorityErrorsKey, value);
        }
    }
}
