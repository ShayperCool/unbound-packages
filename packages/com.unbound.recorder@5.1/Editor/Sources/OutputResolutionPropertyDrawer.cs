// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder
{
    [CustomPropertyDrawer(typeof(OutputResolution))]
    internal class OutputResolutionPropertyDrawer : TargetedPropertyDrawer<OutputResolution>
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            var heightProp = property.FindPropertyRelative("imageHeight");
            bool isCustom = heightProp != null && (ImageHeight)heightProp.intValue == ImageHeight.Custom;
            return isCustom ? (EditorGUIUtility.singleLineHeight * 2.0f + 2.0f) : EditorGUIUtility.singleLineHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            Initialize(property);
            EditorGUI.BeginProperty(position, label, property);

            var heightProp = property.FindPropertyRelative("imageHeight");
            var maxHeightProp = property.FindPropertyRelative("maxSupportedHeight");
            var line1 = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);

            if (heightProp != null)
            {
                var maxH = maxHeightProp != null ? (ImageHeight)maxHeightProp.intValue : ImageHeight.x4320p_8K;
                var selector = new ImageHeightSelector(maxH);
                var current = (ImageHeight)heightProp.intValue;
                var next = selector.Popup(line1, label, current);
                heightProp.intValue = (int)next;

                if (next == ImageHeight.Custom)
                {
                    var wProp = property.FindPropertyRelative("m_CustomWidth");
                    var hProp = property.FindPropertyRelative("m_CustomHeight");
                    var line2 = new Rect(position.x, position.y + EditorGUIUtility.singleLineHeight + 2.0f, position.width, EditorGUIUtility.singleLineHeight);
                    float half = (line2.width - 4.0f) * 0.5f;
                    if (wProp != null)
                        EditorGUI.PropertyField(new Rect(line2.x, line2.y, half, line2.height), wProp, new GUIContent("W"));
                    if (hProp != null)
                        EditorGUI.PropertyField(new Rect(line2.x + half + 4.0f, line2.y, half, line2.height), hProp, new GUIContent("H"));
                }
            }

            EditorGUI.EndProperty();
        }
    }
}
