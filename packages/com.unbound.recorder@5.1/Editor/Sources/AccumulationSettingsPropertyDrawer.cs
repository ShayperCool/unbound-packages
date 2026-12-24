// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder
{
    [CustomPropertyDrawer(typeof(AccumulationSettings))]
    internal class AccumulationSettingsPropertyDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            var captureProp = property.FindPropertyRelative("captureAccumulation");
            if (captureProp == null || !captureProp.boolValue)
                return EditorGUIUtility.singleLineHeight;

            float childrenHeight = TargetedPropertyDrawer<AccumulationSettings>.GetChildrenPropertyHeight(property, "captureAccumulation");
            return EditorGUIUtility.singleLineHeight +
                   (childrenHeight > 0.0f ? EditorGUIUtility.standardVerticalSpacing + childrenHeight : 0.0f);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            var captureProp = property.FindPropertyRelative("captureAccumulation");
            if (captureProp != null)
            {
                var lineRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
                EditorGUI.PropertyField(lineRect, captureProp, new GUIContent("Capture Accumulation"));
                if (captureProp.boolValue)
                {
                    EditorGUI.indentLevel++;
                    float offset = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
                    var subRect = new Rect(position.x, position.y + offset, position.width, Mathf.Max(0.0f, position.height - offset));
                    TargetedPropertyDrawer<AccumulationSettings>.DrawChildrenProperties(subRect, property, "captureAccumulation");
                    EditorGUI.indentLevel--;
                }
            }
            EditorGUI.EndProperty();
        }
    }
}
