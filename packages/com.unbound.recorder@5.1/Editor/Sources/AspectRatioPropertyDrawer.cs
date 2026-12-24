// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder
{
    [CustomPropertyDrawer(typeof(AspectRatio))]
    internal class AspectRatioPropertyDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            var aspectProp = property.FindPropertyRelative("m_ImageAspect");
            bool isCustom = aspectProp != null && (ImageAspect)aspectProp.intValue == ImageAspect.Custom;
            return isCustom ? (EditorGUIUtility.singleLineHeight * 2.0f + 2.0f) : EditorGUIUtility.singleLineHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            var aspectProp = property.FindPropertyRelative("m_ImageAspect");
            var lineRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            if (aspectProp != null)
            {
                EditorGUI.PropertyField(lineRect, aspectProp, label);
                if ((ImageAspect)aspectProp.intValue == ImageAspect.Custom)
                {
                    var xProp = property.FindPropertyRelative("m_CustomAspectX");
                    var yProp = property.FindPropertyRelative("m_CustomAspectY");
                    var secondLine = new Rect(position.x, position.y + EditorGUIUtility.singleLineHeight + 2.0f, position.width, EditorGUIUtility.singleLineHeight);
                    float halfW = (secondLine.width - 4.0f) * 0.5f;
                    if (xProp != null)
                        EditorGUI.PropertyField(new Rect(secondLine.x, secondLine.y, halfW, secondLine.height), xProp, new GUIContent("X"));
                    if (yProp != null)
                        EditorGUI.PropertyField(new Rect(secondLine.x + halfW + 4.0f, secondLine.y, halfW, secondLine.height), yProp, new GUIContent("Y"));
                }
            }
            EditorGUI.EndProperty();
        }
    }
}
