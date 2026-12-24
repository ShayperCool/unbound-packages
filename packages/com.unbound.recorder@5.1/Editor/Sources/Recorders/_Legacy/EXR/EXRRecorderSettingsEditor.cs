// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine;

namespace UnityEditor.Recorder.FrameCapturer
{
    [Obsolete("Legacy EXRRecorder is deprecated.")]
    [CustomEditor(typeof(EXRRecorderSettings))]
    internal class EXRRecorderSettingsEditor : RecorderEditor
    {
        protected override void ImageRenderOptionsGUI()
        {
            EditorGUILayout.HelpBox("Legacy EXRRecorder is deprecated. Use ImageRecorder instead.", MessageType.Warning);
            var selector = serializedObject.FindProperty("m_ImageInputSelector");
            if (selector != null)
                EditorGUILayout.PropertyField(selector, new GUIContent("Capture"), true);
        }
    }
}
