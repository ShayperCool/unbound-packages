#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    public class GridSelectionTransformTool : GridSelectionTool
    {
        private GUIContent m_ToolbarIcon;

        public override GUIContent toolbarIcon
        {
            get
            {
                if (m_ToolbarIcon == null)
                    m_ToolbarIcon = new GUIContent("Transform", "Transform Tilemap Selection");
                return m_ToolbarIcon;
            }
        }

        public GridSelectionTransformTool()
        {
        }

        public override void HandleTool(ref Vector3 position, ref Quaternion rotation, ref Vector3 scale)
        {
            Handles.TransformHandle(ref position, ref rotation, ref scale);
        }
    }
}
#endif
