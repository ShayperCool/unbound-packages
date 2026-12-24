#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditor.Tilemaps
{
    [UxmlElement]
    public partial class TilePaletteClipboardElement : VisualElement
    {
        [Obsolete("TilePaletteClipboardElementFactory is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public class TilePaletteClipboardElementFactory : UxmlFactory<TilePaletteClipboardElement, TilePaletteClipboardElementUxmlTraits>
        {
            public TilePaletteClipboardElementFactory()
            {
            }
        }

        [Obsolete("TilePaletteClipboardElementUxmlTraits is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public class TilePaletteClipboardElementUxmlTraits : VisualElement.UxmlTraits
        {
            public TilePaletteClipboardElementUxmlTraits()
            {
            }
        }

        private bool m_ClipboardUnlocked;
        private Vector3Int m_MouseGridPosition;

        public event Action<bool> clipboardUnlockedChanged;
        public event Action onBrushPicked;

        public Vector3Int clipboardMouseGridPosition => m_MouseGridPosition;

        public bool clipboardUnlocked
        {
            get => m_ClipboardUnlocked;
            set
            {
                if (m_ClipboardUnlocked == value)
                    return;
                m_ClipboardUnlocked = value;
                clipboardUnlockedChanged?.Invoke(value);
            }
        }

        public TilePaletteClipboardElement()
        {
            AddToClassList("tile-palette-clipboard");
        }

        internal void NotifyBrushPicked()
        {
            onBrushPicked?.Invoke();
        }
    }
}
#endif
