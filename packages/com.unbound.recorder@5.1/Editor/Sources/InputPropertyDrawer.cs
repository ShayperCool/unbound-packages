// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder
{
    internal abstract class InputPropertyDrawer<T> : TargetedPropertyDrawer<T> where T : RecorderInputSettings
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float childrenHeight = GetChildrenPropertyHeight(property);
            return childrenHeight > 0.0f ? childrenHeight : EditorGUIUtility.singleLineHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            Initialize(property);
            EditorGUI.BeginProperty(position, label, property);
            DrawChildrenProperties(position, property);
            EditorGUI.EndProperty();
        }
    }
}
