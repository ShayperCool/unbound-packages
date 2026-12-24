// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;

namespace Unity.Notifications
{
    internal class NotificationSetting
    {
        public string Key { get; }
        public string Label { get; }
        public string Tooltip { get; }
        public object Value { get; set; }
        public string[] Dependencies { get; }

        public NotificationSetting(
            string key,
            string label,
            string tooltip,
            object defaultValue,
            string[] dependencies = null)
        {
            Key = key;
            Label = label;
            Tooltip = tooltip;
            Value = defaultValue;
            Dependencies = dependencies ?? Array.Empty<string>();
        }
    }
}
