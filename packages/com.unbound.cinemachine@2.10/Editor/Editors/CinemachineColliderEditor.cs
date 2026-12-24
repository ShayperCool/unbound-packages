// MIT License - Copyright (c) 2026 Unbound Contributors
#if CINEMACHINE_PHYSICS
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    [CustomEditor(typeof(CinemachineCollider))]
    [CanEditMultipleObjects]
    internal class CinemachineColliderEditor : BaseEditor<CinemachineCollider>
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
        }
    }
}
#endif
