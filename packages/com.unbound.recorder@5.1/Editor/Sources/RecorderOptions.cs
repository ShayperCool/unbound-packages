// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

namespace UnityEditor.Recorder
{
    public static class RecorderOptions
    {
        public static bool VerboseMode
        {
            get => RecorderPreferencesSettings.instance.VerboseMode;
            set => RecorderPreferencesSettings.instance.VerboseMode = value;
        }

        public static bool ShowRecorderGameObject
        {
            get => RecorderPreferencesSettings.instance.ShowRecorderGameObject;
            set => RecorderPreferencesSettings.instance.ShowRecorderGameObject = value;
        }
    }
}
