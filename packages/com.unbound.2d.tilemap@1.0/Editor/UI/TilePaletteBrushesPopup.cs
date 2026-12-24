#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditor.Tilemaps
{
    [UxmlElement]
    public sealed partial class TilePaletteBrushesPopup : PopupField<GridBrushBase>
    {
        [Obsolete("TilePaletteBrushesPopupFactory is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public class TilePaletteBrushesPopupFactory : UxmlFactory<TilePaletteBrushesPopup, TilePaletteBrushesPopupUxmlTraits>
        {
            public TilePaletteBrushesPopupFactory()
            {
            }
        }

        [Obsolete("TilePaletteBrushesPopupUxmlTraits is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public class TilePaletteBrushesPopupUxmlTraits : BaseField<GridBrushBase>.UxmlTraits
        {
            public TilePaletteBrushesPopupUxmlTraits()
            {
            }
        }

        public TilePaletteBrushesPopup()
            : this(null)
        {
        }

        public TilePaletteBrushesPopup(string label)
            : base(label)
        {
        }
    }
}
#endif
