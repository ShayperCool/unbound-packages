#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    public sealed class PickingTool : TilemapEditorTool
    {
        protected override string tooltipStringFormat => "Pick or marquee select new brush ({0})";
        protected override string shortcutId => "Grid Painting/Picker";

        public override GUIContent toolbarIcon
        {
            get
            {
                if (m_IconContent == null)
                    m_IconContent = new GUIContent("Pick", GetTooltipText(tooltipStringFormat, shortcutId));
                return m_IconContent;
            }
        }

        public PickingTool()
        {
        }
    }
}
#endif
