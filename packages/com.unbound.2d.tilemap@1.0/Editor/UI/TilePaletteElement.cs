#if UNITY_EDITOR
using System;
using UnityEngine.UIElements;

namespace UnityEditor.Tilemaps
{
    [UxmlElement]
    public partial class TilePaletteElement : VisualElement
    {
        [Obsolete("TilePaletteElementFactory is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public class TilePaletteElementFactory : UxmlFactory<TilePaletteElement, TilePaletteElementUxmlTraits>
        {
            public TilePaletteElementFactory()
            {
            }
        }

        [Obsolete("TilePaletteElementUxmlTraits is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public class TilePaletteElementUxmlTraits : VisualElement.UxmlTraits
        {
            public TilePaletteElementUxmlTraits()
            {
            }
        }

        private readonly TilePaletteClipboardElement m_ClipboardElement;
        private bool m_HideOnPick;

        public event Action onBrushPicked;

        public bool clipboardUnlocked
        {
            get => m_ClipboardElement.clipboardUnlocked;
            set => m_ClipboardElement.clipboardUnlocked = value;
        }

        public bool hideOnPick
        {
            get => m_HideOnPick;
            set => m_HideOnPick = value;
        }

        public TilePaletteElement()
        {
            AddToClassList("tile-palette-root");
            m_ClipboardElement = new TilePaletteClipboardElement();
            m_ClipboardElement.onBrushPicked += HandleBrushPicked;
            Add(m_ClipboardElement);
        }

        private void HandleBrushPicked()
        {
            onBrushPicked?.Invoke();
        }
    }
}
#endif
