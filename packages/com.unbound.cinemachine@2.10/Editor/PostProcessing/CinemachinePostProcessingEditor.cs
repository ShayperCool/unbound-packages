// MIT License - Copyright (c) 2026 Unbound Contributors
#if CINEMACHINE_POST_PROCESSING_V2
using System.Collections.Generic;
using Cinemachine.Editor;
using UnityEditor;
using UnityEngine;

namespace Cinemachine.PostFX.Editor
{
    [CustomEditor(typeof(CinemachinePostProcessing))]
    public sealed class CinemachinePostProcessingEditor : BaseEditor<CinemachinePostProcessing>
    {
        protected override void GetExcludedPropertiesInInspector(List<string> excluded)
        {
            base.GetExcludedPropertiesInInspector(excluded);
            if (Target != null && Target.m_FocusTracking != CinemachinePostProcessing.FocusTrackingMode.CustomTarget)
                excluded.Add(FieldPath(x => x.m_FocusTarget));
            if (Target != null && Target.m_FocusTracking == CinemachinePostProcessing.FocusTrackingMode.None)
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
