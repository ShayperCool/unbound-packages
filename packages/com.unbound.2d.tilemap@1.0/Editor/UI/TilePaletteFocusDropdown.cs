#if UNITY_EDITOR
using System;
using UnityEditor.Toolbars;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace UnityEditor.Tilemaps
{
    [EditorToolbarElement("Tile Palette/Focus Dropdown")]
    [UxmlElement]
    public sealed partial class TilePaletteFocusDropdown : EditorToolbarDropdown
    {
        [Obsolete("TilePaletteFocusDropdownFactory is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public class TilePaletteFocusDropdownFactory : UxmlFactory<TilePaletteFocusDropdown, TilePaletteFocusDropdownUxmlTraits>
        {
            public TilePaletteFocusDropdownFactory()
            {
            }
        }

        [Obsolete("TilePaletteFocusDropdownUxmlTraits is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public class TilePaletteFocusDropdownUxmlTraits : ToolbarButton.UxmlTraits
        {
            public TilePaletteFocusDropdownUxmlTraits()
            {
            }
        }

        public TilePaletteFocusDropdown()
        {
        }
    }
}
#endif
