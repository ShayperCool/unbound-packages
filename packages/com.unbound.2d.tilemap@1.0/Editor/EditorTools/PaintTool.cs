#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    public sealed class PaintTool : TilemapEditorTool
    {
        protected override string tooltipStringFormat => "Paint with active brush ({0})";
        protected override string shortcutId => "Grid Painting/Brush";

        public override GUIContent toolbarIcon
        {
            get
            {
                if (m_IconContent == null)
                    m_IconContent = new GUIContent("Paint", GetTooltipText(tooltipStringFormat, shortcutId));
                return m_IconContent;
            }
        }

        public PaintTool()
        {
        }
    }
}
#endif
