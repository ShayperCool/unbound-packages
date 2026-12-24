#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    public sealed class MoveTool : TilemapEditorTool
    {
        protected override string tooltipStringFormat => "Move selection with active brush ({0})";
        protected override string shortcutId => "Grid Painting/Move";

        public override GUIContent toolbarIcon
        {
            get
            {
                if (m_IconContent == null)
                    m_IconContent = new GUIContent("Move", GetTooltipText(tooltipStringFormat, shortcutId));
                return m_IconContent;
            }
        }

        public MoveTool()
        {
        }
    }
}
#endif
