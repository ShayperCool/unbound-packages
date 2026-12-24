#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditor.Tilemaps
{
    [UxmlElement]
    public sealed partial class TilePaletteActiveTargetsPopup : PopupField<GameObject>
    {
        [Obsolete("TilePaletteActiveTargetsPopupFactory is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public class TilePaletteActiveTargetsPopupFactory : UxmlFactory<TilePaletteActiveTargetsPopup, TilePaletteActiveTargetsPopupUxmlTraits>
        {
            public TilePaletteActiveTargetsPopupFactory()
            {
            }
        }

        [Obsolete("TilePaletteActiveTargetsPopupUxmlTraits is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public class TilePaletteActiveTargetsPopupUxmlTraits : BaseField<GameObject>.UxmlTraits
        {
            public TilePaletteActiveTargetsPopupUxmlTraits()
            {
            }
        }

        public TilePaletteActiveTargetsPopup()
            : this(null)
        {
        }

        public TilePaletteActiveTargetsPopup(string label)
            : base(label)
        {
        }
    }
}
#endif
