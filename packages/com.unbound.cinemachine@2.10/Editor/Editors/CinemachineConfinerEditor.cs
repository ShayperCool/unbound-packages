// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    [CustomEditor(typeof(CinemachineConfiner))]
    [CanEditMultipleObjects]
    internal class CinemachineConfinerEditor : BaseEditor<CinemachineConfiner>
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            if (Target != null && GUILayout.Button("Invalidate Path Cache")) Target.InvalidatePathCache();
        }
    }
}
