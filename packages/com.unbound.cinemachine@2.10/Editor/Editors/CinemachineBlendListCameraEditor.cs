// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    [CustomEditor(typeof(CinemachineBlendListCamera))]
    [CanEditMultipleObjects]
    internal class CinemachineBlendListCameraEditor : CinemachineVirtualCameraBaseEditor<CinemachineBlendListCamera>
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
        }
    }
}
