// MIT License - Copyright (c) 2026 Unbound Contributors
#if CINEMACHINE_TIMELINE
using Cinemachine;
using Cinemachine.Editor;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CinemachineShot))]
internal sealed class CinemachineShotEditor : BaseEditor<CinemachineShot>
{
    public override void OnInspectorGUI()
    {
        BeginInspector();
        DrawRemainingPropertiesInInspector();
    }
}
#endif
