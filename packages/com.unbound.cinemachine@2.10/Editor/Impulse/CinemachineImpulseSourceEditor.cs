// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    [CustomEditor(typeof(CinemachineImpulseSource))]
    [CanEditMultipleObjects]
    internal class CinemachineImpulseSourceEditor : BaseEditor<CinemachineImpulseSource>
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            if (Target != null && Application.isPlaying && GUILayout.Button("Generate Impulse")) Target.GenerateImpulse();
        }
    }
}
