// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder.Encoder
{
    [CustomPropertyDrawer(typeof(ProResEncoderSettings))]
    internal class ProResEncoderSettingsPropertyDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float h = TargetedPropertyDrawer<ProResEncoderSettings>.GetChildrenPropertyHeight(property);
            return h > 0.0f ? h : EditorGUIUtility.singleLineHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            TargetedPropertyDrawer<ProResEncoderSettings>.DrawChildrenProperties(position, property);
            EditorGUI.EndProperty();
        }
    }
}
