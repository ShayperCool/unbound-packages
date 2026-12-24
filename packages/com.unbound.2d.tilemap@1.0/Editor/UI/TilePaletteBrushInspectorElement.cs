#if UNITY_EDITOR
using System;
using UnityEngine.UIElements;

namespace UnityEditor.Tilemaps
{
    [UxmlElement]
    public partial class TilePaletteBrushInspectorElement : IMGUIContainer
    {
        [Obsolete("TilePaletteBrushInspectorElementFactory is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public class TilePaletteBrushInspectorElementFactory : UxmlFactory<TilePaletteBrushInspectorElement, TilePaletteBrushInspectorElementUxmlTraits>
        {
            public TilePaletteBrushInspectorElementFactory()
            {
            }
        }

        [Obsolete("TilePaletteBrushInspectorElementUxmlTraits is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public class TilePaletteBrushInspectorElementUxmlTraits : IMGUIContainer.UxmlTraits
        {
            public TilePaletteBrushInspectorElementUxmlTraits()
            {
            }
        }

        public TilePaletteBrushInspectorElement()
        {
            onGUIHandler = DrawBrushInspectorGUI;
        }

        private static void DrawBrushInspectorGUI()
        {
            GridBrushEditorBase editor = GridPaintingState.activeBrushEditor;
            if (editor != null)
                editor.OnPaintInspectorGUI();
        }
    }
}
#endif
