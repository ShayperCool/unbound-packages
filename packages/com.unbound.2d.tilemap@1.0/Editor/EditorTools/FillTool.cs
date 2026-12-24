#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    public sealed class FillTool : TilemapEditorTool
    {
        protected override string tooltipStringFormat => "Flood fill with active brush ({0})";
        protected override string shortcutId => "Grid Painting/Fill";

        public override GUIContent toolbarIcon
        {
            get
            {
                if (m_IconContent == null)
                    m_IconContent = new GUIContent("Fill", GetTooltipText(tooltipStringFormat, shortcutId));
                return m_IconContent;
            }
        }

        public FillTool()
        {
        }
    }
}
#endif
