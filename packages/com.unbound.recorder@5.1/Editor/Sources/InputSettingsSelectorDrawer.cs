// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System.ComponentModel;
using System.Reflection;
using UnityEngine;

namespace UnityEditor.Recorder
{
    [CustomPropertyDrawer(typeof(InputSettingsSelector), true)]
    internal class InputSettingsSelectorDrawer : TargetedPropertyDrawer<InputSettingsSelector>
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            Initialize(property);
            float height = EditorGUIUtility.singleLineHeight + 2.0f;
            var selectedProp = property.FindPropertyRelative("m_Selected");
            if (selectedProp != null && !string.IsNullOrEmpty(selectedProp.stringValue))
            {
                var activeInput = property.FindPropertyRelative(selectedProp.stringValue);
                if (activeInput != null)
                    height += EditorGUI.GetPropertyHeight(activeInput, GUIContent.none, true);
            }
            return height;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            Initialize(property);
            EditorGUI.BeginProperty(position, label, property);

            var selectedProp = property.FindPropertyRelative("m_Selected");
            if (target != null && selectedProp != null)
            {
                var fields = target.GetInputFields();
                var names = new string[fields.Count];
                int currentIdx = 0;
                for (int i = 0; i < fields.Count; i++)
                {
                    var dn = fields[i].FieldType.GetCustomAttribute<DisplayNameAttribute>(false);
                    names[i] = dn != null ? dn.DisplayName : ObjectNames.NicifyVariableName(fields[i].Name);
                    if (fields[i].Name == selectedProp.stringValue)
                        currentIdx = i;
                }

                var headerRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
                int nextIdx = EditorGUI.Popup(headerRect, label.text, currentIdx, names);
                if (nextIdx >= 0 && nextIdx < fields.Count)
                    selectedProp.stringValue = fields[nextIdx].Name;

                var activeInput = property.FindPropertyRelative(selectedProp.stringValue);
                if (activeInput != null)
                {
                    var bodyRect = new Rect(position.x, position.y + EditorGUIUtility.singleLineHeight + 2.0f, position.width, position.height - EditorGUIUtility.singleLineHeight - 2.0f);
                    EditorGUI.PropertyField(bodyRect, activeInput, GUIContent.none, true);
                }
            }

            EditorGUI.EndProperty();
        }
    }
}
