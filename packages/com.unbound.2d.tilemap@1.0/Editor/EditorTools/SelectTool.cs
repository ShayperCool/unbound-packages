#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    public sealed class SelectTool : TilemapEditorTool
    {
        protected override string tooltipStringFormat => "Select an area of the grid ({0})";
        protected override string shortcutId => "Grid Painting/Select";

        public override GUIContent toolbarIcon
        {
            get
            {
                if (m_IconContent == null)
                    m_IconContent = new GUIContent("Select", GetTooltipText(tooltipStringFormat, shortcutId));
                return m_IconContent;
            }
        }

        public SelectTool()
        {
        }
    }
}
#endif
