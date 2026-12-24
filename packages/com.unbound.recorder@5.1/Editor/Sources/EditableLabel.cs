// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine.UIElements;

namespace UnityEditor.Recorder
{
    internal class EditableLabel : VisualElement
    {
        private readonly Label m_Label;
        private readonly TextField m_TextField;
        private readonly Action<string> m_OnValueChanged;

        public EditableLabel(string initialText, Action<string> onValueChanged = null)
        {
            m_OnValueChanged = onValueChanged;
            m_Label = new Label(initialText ?? string.Empty);
            m_TextField = new TextField { value = initialText ?? string.Empty };
            m_TextField.style.display = DisplayStyle.None;

            m_Label.RegisterCallback<MouseDownEvent>(evt =>
            {
                if (evt.clickCount == 2)
                    BeginEdit();
            });

            m_TextField.RegisterCallback<FocusOutEvent>(_ => EndEdit());
            m_TextField.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == UnityEngine.KeyCode.Return || evt.keyCode == UnityEngine.KeyCode.KeypadEnter)
                    EndEdit();
            });

            Add(m_Label);
            Add(m_TextField);
        }

        public string Text
        {
            get => m_Label.text;
            set
            {
                m_Label.text = value ?? string.Empty;
                m_TextField.value = m_Label.text;
            }
        }

        public void BeginEdit()
        {
            m_Label.style.display = DisplayStyle.None;
            m_TextField.style.display = DisplayStyle.Flex;
            m_TextField.value = m_Label.text;
            m_TextField.Focus();
        }

        private void EndEdit()
        {
            m_Label.text = m_TextField.value;
            m_TextField.style.display = DisplayStyle.None;
            m_Label.style.display = DisplayStyle.Flex;
            m_OnValueChanged?.Invoke(m_Label.text);
        }
    }
}
