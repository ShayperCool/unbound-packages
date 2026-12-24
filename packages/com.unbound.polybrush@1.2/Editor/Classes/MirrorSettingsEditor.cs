// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal static class MirrorSettingsEditor
    {
        internal static MirrorSettings DrawGUI(MirrorSettings settings)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Mirroring", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            bool mx = (settings.Axes & BrushMirror.X) != 0;
            bool my = (settings.Axes & BrushMirror.Y) != 0;
            bool mz = (settings.Axes & BrushMirror.Z) != 0;

            mx = GUILayout.Toggle(mx, "X", EditorStyles.miniButtonLeft);
            my = GUILayout.Toggle(my, "Y", EditorStyles.miniButtonMid);
            mz = GUILayout.Toggle(mz, "Z", EditorStyles.miniButtonRight);
            EditorGUILayout.EndHorizontal();

            BrushMirror axes = BrushMirror.None;
            if (mx) axes |= BrushMirror.X;
            if (my) axes |= BrushMirror.Y;
            if (mz) axes |= BrushMirror.Z;
            settings.Axes = axes;

            settings.Space = (MirrorCoordinateSpace)EditorGUILayout.EnumPopup("Space", settings.Space);
            EditorGUILayout.EndVertical();
            return settings;
        }
    }
}
