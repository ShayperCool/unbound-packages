#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    public class GridSelectionMoveTool : GridSelectionTool
    {
        private GUIContent m_ToolbarIcon;

        public override GUIContent toolbarIcon
        {
            get
            {
                if (m_ToolbarIcon == null)
                    m_ToolbarIcon = new GUIContent("Move", "Move Tilemap Selection");
                return m_ToolbarIcon;
            }
        }

        public GridSelectionMoveTool()
        {
        }

        public override void HandleTool(ref Vector3 position, ref Quaternion rotation, ref Vector3 scale)
        {
            position = Handles.PositionHandle(position, rotation);
        }
    }
}
#endif
