// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    [CustomEditor(typeof(CinemachineClearShot))]
    [CanEditMultipleObjects]
    internal class CinemachineClearShotEditor : CinemachineVirtualCameraBaseEditor<CinemachineClearShot>
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            if (Target != null && Target.m_RandomizeChoice && GUILayout.Button("Reset Randomization")) Target.ResetRandomization();
        }
    }
}
