#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    public class GridSelectionScaleTool : GridSelectionTool
    {
        private GUIContent m_ToolbarIcon;

        public override GUIContent toolbarIcon
        {
            get
            {
                if (m_ToolbarIcon == null)
                    m_ToolbarIcon = new GUIContent("Scale", "Scale Tilemap Selection");
                return m_ToolbarIcon;
            }
        }

        public GridSelectionScaleTool()
        {
        }

        public override void HandleTool(ref Vector3 position, ref Quaternion rotation, ref Vector3 scale)
        {
            scale = Handles.ScaleHandle(scale, position, rotation, HandleUtility.GetHandleSize(position));
        }
    }
}
#endif
