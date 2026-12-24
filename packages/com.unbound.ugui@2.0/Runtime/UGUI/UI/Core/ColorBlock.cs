// Clean-room Unbound UGUI ColorBlock (MIT License)
using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEngine.UI
{
    [Serializable]
    public partial struct ColorBlock : IEquatable<ColorBlock>
    {
        [FormerlySerializedAs("normalColor")]
        [SerializeField] private Color m_NormalColor;
        [FormerlySerializedAs("highlightedColor")]
        [SerializeField] private Color m_HighlightedColor;
        [FormerlySerializedAs("pressedColor")]
        [SerializeField] private Color m_PressedColor;
        [FormerlySerializedAs("m_HighlightedColor")]
        [SerializeField] private Color m_SelectedColor;
        [FormerlySerializedAs("disabledColor")]
        [SerializeField] private Color m_DisabledColor;
        [Range(1, 5)] [SerializeField] private float m_ColorMultiplier;
        [FormerlySerializedAs("fadeDuration")]
        [SerializeField] private float m_FadeDuration;

        public Color normalColor { get => m_NormalColor; set => m_NormalColor = value; }
        public Color highlightedColor { get => m_HighlightedColor; set => m_HighlightedColor = value; }
        public Color pressedColor { get => m_PressedColor; set => m_PressedColor = value; }
        public Color selectedColor { get => m_SelectedColor; set => m_SelectedColor = value; }
        public Color disabledColor { get => m_DisabledColor; set => m_DisabledColor = value; }
        public float colorMultiplier { get => m_ColorMultiplier; set => m_ColorMultiplier = value; }
        public float fadeDuration { get => m_FadeDuration; set => m_FadeDuration = value; }

        public static ColorBlock defaultColorBlock = new ColorBlock
        {
            m_NormalColor = new Color32(255, 255, 255, 255),
            m_HighlightedColor = new Color32(245, 245, 245, 255),
            m_PressedColor = new Color32(200, 200, 200, 255),
            m_SelectedColor = new Color32(245, 245, 245, 255),
            m_DisabledColor = new Color32(200, 200, 200, 128),
            m_ColorMultiplier = 1.0f,
            m_FadeDuration = 0.1f
        };

        public override bool Equals(object obj) => obj is ColorBlock other && Equals(other);

        public bool Equals(ColorBlock other)
        {
            return normalColor == other.normalColor &&
                   highlightedColor == other.highlightedColor &&
                   pressedColor == other.pressedColor &&
                   selectedColor == other.selectedColor &&
                   disabledColor == other.disabledColor &&
                   colorMultiplier == other.colorMultiplier &&
                   fadeDuration == other.fadeDuration;
        }

        public static bool operator ==(ColorBlock point1, ColorBlock point2) => point1.Equals(point2);
        public static bool operator !=(ColorBlock point1, ColorBlock point2) => !point1.Equals(point2);

        public override int GetHashCode() => base.GetHashCode();
    }
}
