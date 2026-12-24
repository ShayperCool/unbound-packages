#if UNITY_EDITOR
using System;
using UnityEditor.Toolbars;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace UnityEditor.Tilemaps
{
    [EditorToolbarElement("Tile Palette/Brushes Button")]
    [UxmlElement]
    public sealed partial class TilePaletteBrushesButton : EditorToolbarDropdown
    {
        [Obsolete("TilePaletteBrushesButtonFactory is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public class TilePaletteBrushesButtonFactory : UxmlFactory<TilePaletteBrushesButton, TilePaletteBrushesButtonUxmlTraits>
        {
            public TilePaletteBrushesButtonFactory()
            {
            }
        }

        [Obsolete("TilePaletteBrushesButtonUxmlTraits is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public class TilePaletteBrushesButtonUxmlTraits : ToolbarButton.UxmlTraits
        {
            public TilePaletteBrushesButtonUxmlTraits()
            {
            }
        }

        public TilePaletteBrushesButton()
        {
        }
    }
}
#endif
