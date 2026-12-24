#if UNITY_EDITOR
using UnityEngine.UIElements;

namespace UnityEditor.Tilemaps
{
    [UxmlElement]
    public partial class TilePaletteClipboardErrorElement : VisualElement
    {
        private readonly Label m_Label;

        public TilePaletteClipboardErrorElement()
        {
            m_Label = new Label();
            Add(m_Label);
        }

        public void ClearText()
        {
            m_Label.text = string.Empty;
        }

        public void SetEmptyPaletteText()
        {
            m_Label.text = "Drag Tile, Sprite or Sprite Texture assets here.";
        }

        public void SetInvalidDragAndDropText()
        {
            m_Label.text = "This asset cannot be dragged into the Tile Palette.";
        }

        public void SetInvalidGridText()
        {
            m_Label.text = "This Tile Palette is missing a valid Grid component.";
        }

        public void SetInvalidPaletteText()
        {
            m_Label.text = "Select a valid Tile Palette asset.";
        }
    }
}
#endif
