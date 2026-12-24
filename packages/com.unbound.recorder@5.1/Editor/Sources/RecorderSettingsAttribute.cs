// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;

namespace UnityEditor.Recorder
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public class RecorderSettingsAttribute : Attribute
    {
        internal Type recorderType { get; }
        internal string displayName { get; }
        internal string iconName { get; }

        public RecorderSettingsAttribute(Type recorderType, string displayName)
        {
            this.recorderType = recorderType;
            this.displayName = displayName;
            this.iconName = null;
        }

        public RecorderSettingsAttribute(Type recorderType, string displayName, string iconName)
        {
            this.recorderType = recorderType;
            this.displayName = displayName;
            this.iconName = iconName;
        }
    }
}
