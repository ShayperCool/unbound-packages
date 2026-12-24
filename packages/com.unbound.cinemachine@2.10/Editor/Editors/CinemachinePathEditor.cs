// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    [CustomEditor(typeof(CinemachinePath))]
    [CanEditMultipleObjects]
    internal class CinemachinePathEditor : BaseEditor<CinemachinePath>
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            if (Target != null && GUILayout.Button("Invalidate Distance Cache")) Target.InvalidateDistanceCache();
        }
    }
}
