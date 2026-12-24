// MIT License - Copyright (c) 2026 Unbound Contributors
#if CINEMACHINE_URP || CINEMACHINE_HDRP
using System.Collections.Generic;
using Cinemachine.Editor;
using UnityEditor;
using UnityEngine;

namespace Cinemachine.PostFX.Editor
{
    [CustomEditor(typeof(CinemachineVolumeSettings))]
    public sealed class CinemachineVolumeSettingsEditor : BaseEditor<CinemachineVolumeSettings>
    {
        protected override void GetExcludedPropertiesInInspector(List<string> excluded)
        {
            base.GetExcludedPropertiesInInspector(excluded);
            if (Target != null && Target.m_FocusTracking != CinemachineVolumeSettings.FocusTrackingMode.CustomTarget)
                excluded.Add(FieldPath(x => x.m_FocusTarget));
            if (Target != null && Target.m_FocusTracking == CinemachineVolumeSettings.FocusTrackingMode.None)
                excluded.Add(FieldPath(x => x.m_FocusOffset));
        }

        public override void OnInspectorGUI()
        {
            BeginInspector();
            DrawRemainingPropertiesInInspector();
            if (Target != null && Target.m_Profile != null && GUILayout.Button("Invalidate Cached Profile"))
                Target.InvalidateCachedProfile();
        }
    }
}
#endif
