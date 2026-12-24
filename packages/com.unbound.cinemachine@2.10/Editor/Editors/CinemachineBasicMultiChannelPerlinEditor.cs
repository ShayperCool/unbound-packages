// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    [CustomEditor(typeof(CinemachineBasicMultiChannelPerlin))]
    [CanEditMultipleObjects]
    internal class CinemachineBasicMultiChannelPerlinEditor : BaseEditor<CinemachineBasicMultiChannelPerlin>
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            if (Target != null && GUILayout.Button("Re-Seed Noise")) { Undo.RecordObject(Target, "Re-Seed Noise"); Target.ReSeed(); }
        }
    }
}
