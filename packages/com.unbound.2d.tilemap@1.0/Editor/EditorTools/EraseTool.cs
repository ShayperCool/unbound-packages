#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    public sealed class EraseTool : TilemapEditorTool
    {
        protected override string tooltipStringFormat => "Erase with active brush ({0})";
        protected override string shortcutId => "Grid Painting/Erase";

        public override GUIContent toolbarIcon
        {
            get
            {
                if (m_IconContent == null)
                    m_IconContent = new GUIContent("Erase", GetTooltipText(tooltipStringFormat, shortcutId));
                return m_IconContent;
            }
        }

        public EraseTool()
        {
        }
    }
}
#endif
