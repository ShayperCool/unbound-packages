#if UNITY_EDITOR
using System;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditor.Tilemaps
{
    [EditorToolbarElement("Tools/Tile Palette Active Palette")]
    [UxmlElement]
    public sealed partial class TilePaletteActivePalettePopup : PopupField<GameObject>
    {
        [Obsolete("TilePaletteActivePalettePopupFactory is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public class TilePaletteActivePalettePopupFactory : UxmlFactory<TilePaletteActivePalettePopup, TilePaletteActivePalettePopupUxmlTraits>
        {
            public TilePaletteActivePalettePopupFactory()
            {
            }
        }

        [Obsolete("TilePaletteActivePalettePopupUxmlTraits is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public class TilePaletteActivePalettePopupUxmlTraits : BaseField<GameObject>.UxmlTraits
        {
            public TilePaletteActivePalettePopupUxmlTraits()
            {
            }
        }

        public TilePaletteActivePalettePopup()
            : this(null)
        {
        }

        public TilePaletteActivePalettePopup(string label)
            : base(label)
        {
        }
    }
}
#endif
