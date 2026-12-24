#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    internal class GridPaintPaletteClipboard : PaintableGrid
    {
        [SerializeField]
        private GridPaletteUtility.GridPaletteType m_FirstUserPaletteType = GridPaletteUtility.GridPaletteType.Rectangle;

        [SerializeField]
        public GridLayout.CellSwizzle m_CameraSwizzleView;

        [SerializeField]
        private GameObject m_PaletteInstance;

        internal GameObject paletteInstance
        {
            get => m_PaletteInstance;
            set => m_PaletteInstance = value;
        }

        internal GridPaletteUtility.GridPaletteType firstUserPaletteType
        {
            get => m_FirstUserPaletteType;
            set => m_FirstUserPaletteType = value;
        }
    }
}
#endif
