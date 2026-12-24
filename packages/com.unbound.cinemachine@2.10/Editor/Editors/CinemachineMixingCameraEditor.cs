// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    [CustomEditor(typeof(CinemachineMixingCamera))]
    [CanEditMultipleObjects]
    internal class CinemachineMixingCameraEditor : CinemachineVirtualCameraBaseEditor<CinemachineMixingCamera>
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
        }
    }
}
