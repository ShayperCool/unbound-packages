#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    public sealed class BoxTool : TilemapEditorTool
    {
        protected override string tooltipStringFormat => "Paint a filled box with active brush ({0})";
        protected override string shortcutId => "Grid Painting/Rectangle";

        public override GUIContent toolbarIcon
        {
            get
            {
                if (m_IconContent == null)
                    m_IconContent = new GUIContent("Box", GetTooltipText(tooltipStringFormat, shortcutId));
                return m_IconContent;
            }
        }

        public BoxTool()
        {
        }
    }
}
#endif
