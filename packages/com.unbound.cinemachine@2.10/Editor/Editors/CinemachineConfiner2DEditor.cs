// MIT License - Copyright (c) 2026 Unbound Contributors
#if CINEMACHINE_PHYSICS_2D
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    [CustomEditor(typeof(CinemachineConfiner2D))]
    [CanEditMultipleObjects]
    internal class CinemachineConfiner2DEditor : BaseEditor<CinemachineConfiner2D>
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            if (Target != null && GUILayout.Button("Invalidate Cache")) Target.InvalidateCache();
        }
    }
}
#endif
