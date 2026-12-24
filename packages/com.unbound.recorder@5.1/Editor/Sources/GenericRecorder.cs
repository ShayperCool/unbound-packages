// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

namespace UnityEditor.Recorder
{
    public abstract class GenericRecorder<T> : Recorder where T : RecorderSettings
    {
        public T Settings
        {
            get => SettingsBase as T;
            set => SettingsBase = value;
        }
    }
}
