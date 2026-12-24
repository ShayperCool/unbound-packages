// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine;

namespace UnityEditor.Recorder
{
    [Obsolete("The GIFRecorder is deprecated")]
    [CustomEditor(typeof(GIFRecorderSettings))]
    internal class GIFRecorderSettingsEditor : RecorderEditor
    {
        protected override void ImageRenderOptionsGUI()
        {
            EditorGUILayout.HelpBox("GIFRecorder is deprecated. Use MovieRecorder with GifEncoderSettings instead.", MessageType.Warning);
            var selector = serializedObject.FindProperty("m_ImageInputSelector");
            if (selector != null)
                EditorGUILayout.PropertyField(selector, new GUIContent("Capture"), true);
        }
    }
}
