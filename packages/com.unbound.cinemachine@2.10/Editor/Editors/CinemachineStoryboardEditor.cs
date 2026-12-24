// MIT License - Copyright (c) 2026 Unbound Contributors
#if CINEMACHINE_UGUI
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    [CustomEditor(typeof(CinemachineStoryboard))]
    [CanEditMultipleObjects]
    internal class CinemachineStoryboardEditor : BaseEditor<CinemachineStoryboard>
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
        }
    }
}
#endif
