// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;
using UnityEngine.Recorder;

namespace UnityEditor.Recorder
{
    [CustomEditor(typeof(RecorderBindings))]
    internal class RecorderBindingsEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var bindings = target as RecorderBindings;
            if (bindings == null)
                return;

            EditorGUILayout.HelpBox(
                bindings.IsEmpty()
                    ? "No Recorder scene bindings are currently stored."
                    : "Stores scene object bindings used by Recorder inputs.",
                MessageType.Info);

            serializedObject.Update();
            DrawDefaultInspector();
            serializedObject.ApplyModifiedProperties();
        }
    }
}
