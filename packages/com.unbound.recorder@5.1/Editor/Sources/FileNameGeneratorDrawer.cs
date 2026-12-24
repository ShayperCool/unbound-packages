// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder
{
    [CustomPropertyDrawer(typeof(FileNameGenerator))]
    internal class FileNameGeneratorDrawer : TargetedPropertyDrawer<FileNameGenerator>
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUIUtility.singleLineHeight * 2.0f + 4.0f;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            Initialize(property);
            EditorGUI.BeginProperty(position, label, property);
            var fileNameProp = property.FindPropertyRelative("m_FileName");
            var pathProp = property.FindPropertyRelative("m_Path");

            var line1 = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            var line2 = new Rect(position.x, position.y + EditorGUIUtility.singleLineHeight + 2.0f, position.width, EditorGUIUtility.singleLineHeight);

            if (fileNameProp != null)
                EditorGUI.PropertyField(line1, fileNameProp, new GUIContent("File Name"));
            if (pathProp != null)
                EditorGUI.PropertyField(line2, pathProp, new GUIContent("Path"));

            EditorGUI.EndProperty();
        }
    }
}
