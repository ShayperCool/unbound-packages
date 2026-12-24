// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine.UIElements;

namespace UnityEditor.Recorder
{
    internal class RecorderItem : VisualElement
    {
        public RecorderSettings Settings { get; }
        public Toggle EnabledToggle { get; }
        public EditableLabel NameLabel { get; }

        public RecorderItem(RecorderSettings settings, Action<RecorderItem> onSelected)
        {
            Settings = settings;
            AddToClassList("recorder-item");

            EnabledToggle = new Toggle { value = settings != null && settings.Enabled };
            EnabledToggle.RegisterValueChangedCallback(evt =>
            {
                if (Settings != null)
                    Settings.Enabled = evt.newValue;
            });

            NameLabel = new EditableLabel(settings != null ? settings.name : string.Empty, newName =>
            {
                if (Settings != null)
                    Settings.name = newName;
            });

            Add(EnabledToggle);
            Add(NameLabel);

            RegisterCallback<MouseDownEvent>(_ => onSelected?.Invoke(this));
        }

        public void SetSelected(bool selected)
        {
            UIElementHelper.ToggleClass(this, "recorder-item--selected", selected);
        }
    }
}
