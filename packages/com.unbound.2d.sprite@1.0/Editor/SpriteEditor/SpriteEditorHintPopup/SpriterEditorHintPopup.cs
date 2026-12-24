#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditor.U2D.Sprites
{
    internal class SpriterEditorHintPopup : VisualElement
    {
        private readonly Label m_Label;

        public SpriterEditorHintPopup()
        {
            m_Label = new Label();
            Add(m_Label);
        }

        public string text
        {
            get => m_Label.text;
            set => m_Label.text = value ?? string.Empty;
        }
    }
}
#endif
