#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    public class GridSelectionRotateTool : GridSelectionTool
    {
        private GUIContent m_ToolbarIcon;

        public override GUIContent toolbarIcon
        {
            get
            {
                if (m_ToolbarIcon == null)
                    m_ToolbarIcon = new GUIContent("Rotate", "Rotate Tilemap Selection");
                return m_ToolbarIcon;
            }
        }

        public GridSelectionRotateTool()
        {
        }

        public override void HandleTool(ref Vector3 position, ref Quaternion rotation, ref Vector3 scale)
        {
            rotation = Handles.RotationHandle(rotation, position);
        }
    }
}
#endif
