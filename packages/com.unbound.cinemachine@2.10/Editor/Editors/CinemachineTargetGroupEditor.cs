// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    [CustomEditor(typeof(CinemachineTargetGroup))]
    [CanEditMultipleObjects]
    internal class CinemachineTargetGroupEditor : BaseEditor<CinemachineTargetGroup>
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            if (Target != null && GUILayout.Button("Update Bounds Now")) Target.DoUpdate();
        }
    }
}
