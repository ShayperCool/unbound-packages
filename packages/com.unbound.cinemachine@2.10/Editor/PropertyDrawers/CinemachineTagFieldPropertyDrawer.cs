// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    [CustomPropertyDrawer(typeof(TagFieldAttribute))]
    internal sealed class CinemachineTagFieldPropertyDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect rect, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType == SerializedPropertyType.String)
            {
                EditorGUI.BeginProperty(rect, label, property);
                string current = property.stringValue;
                string next = EditorGUI.TagField(rect, label, string.IsNullOrEmpty(current) ? "Untagged" : current);
                if (next == "Untagged" && string.IsNullOrEmpty(current))
                    next = string.Empty;
                property.stringValue = next;
                EditorGUI.EndProperty();
            }
            else
            {
                EditorGUI.PropertyField(rect, property, label);
            }
        }
    }
}
