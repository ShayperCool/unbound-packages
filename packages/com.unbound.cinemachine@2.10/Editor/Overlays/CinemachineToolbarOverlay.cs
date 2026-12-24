// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEditor.EditorTools;
using UnityEngine;

namespace Cinemachine.Editor
{
    public abstract class CinemachineTool : EditorTool, IDrawSelectedHandles
    {
        private GUIContent m_IconContent;

        protected abstract GUIContent GetIcon();

        public override GUIContent toolbarIcon
        {
            get
            {
                if (m_IconContent == null)
                    m_IconContent = GetIcon();
                return m_IconContent;
            }
        }

        public override bool IsAvailable()
        {
            return target is CinemachineVirtualCameraBase;
        }

        public override void OnActivated()
        {
            SceneView.RepaintAll();
        }

        public override void OnWillBeDeactivated()
        {
            SceneView.RepaintAll();
        }

        public void OnDrawHandles()
        {
            if (target is CinemachineVirtualCameraBase vcam)
                CinemachineBrainEditor.DrawVirtualCameraBaseGizmos(vcam, GizmoType.Selected);
        }
    }
}
