// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    internal static class CinemachineSettings
    {
        public static class CinemachineCoreSettings
        {
            private const string kShowInGameGuidesKey = "CNMCN_Core_ShowInGameGuides";
            private const string kActiveGizmoColorKey = "CNMCN_Core_Active_Gizmo_Color";
            private const string kInactiveGizmoColorKey = "CNMCN_Core_Inactive_Gizmo_Color";

            public static bool ShowInGameGuides
            {
                get => EditorPrefs.GetBool(kShowInGameGuidesKey, true);
                set => EditorPrefs.SetBool(kShowInGameGuidesKey, value);
            }

            public static Color ActiveGizmoColour
            {
                get => new Color(EditorPrefs.GetFloat(kActiveGizmoColorKey + "_r", 1f),
                                 EditorPrefs.GetFloat(kActiveGizmoColorKey + "_g", 0.3f),
                                 EditorPrefs.GetFloat(kActiveGizmoColorKey + "_b", 0.1f), 1f);
                set
                {
                    EditorPrefs.SetFloat(kActiveGizmoColorKey + "_r", value.r);
                    EditorPrefs.SetFloat(kActiveGizmoColorKey + "_g", value.g);
                    EditorPrefs.SetFloat(kActiveGizmoColorKey + "_b", value.b);
                }
            }

            public static Color InactiveGizmoColour
            {
                get => new Color(EditorPrefs.GetFloat(kInactiveGizmoColorKey + "_r", 0.5f),
                                 EditorPrefs.GetFloat(kInactiveGizmoColorKey + "_g", 0.7f),
                                 EditorPrefs.GetFloat(kInactiveGizmoColorKey + "_b", 1f), 1f);
                set
                {
                    EditorPrefs.SetFloat(kInactiveGizmoColorKey + "_r", value.r);
                    EditorPrefs.SetFloat(kInactiveGizmoColorKey + "_g", value.g);
                    EditorPrefs.SetFloat(kInactiveGizmoColorKey + "_b", value.b);
                }
            }
        }
    }
}
