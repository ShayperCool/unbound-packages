#if UNITY_EDITOR
using System;
using UnityEngine.UIElements;

namespace UnityEditor.Tilemaps
{
    [UxmlElement]
    public partial class GridPaintingToolbar : VisualElement
    {
        [Obsolete("GridPaintingToolbarFactory is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public class GridPaintingToolbarFactory : UxmlFactory<GridPaintingToolbar, GridPaintingToolbarUxmlTraits>
        {
            public GridPaintingToolbarFactory()
            {
            }
        }

        [Obsolete("GridPaintingToolbarUxmlTraits is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public class GridPaintingToolbarUxmlTraits : VisualElement.UxmlTraits
        {
            public GridPaintingToolbarUxmlTraits()
            {
            }
        }

        private readonly EditorWindow m_EditorWindow;

        public GridPaintingToolbar()
            : this(null)
        {
        }

        public GridPaintingToolbar(EditorWindow editorWindow)
        {
            m_EditorWindow = editorWindow;
            AddToClassList("tile-palette-toolbar");
        }
    }
}
#endif
