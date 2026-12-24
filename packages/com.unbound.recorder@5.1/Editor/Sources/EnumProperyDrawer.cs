// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine;

namespace UnityEditor.Recorder
{
    internal abstract class EnumProperyDrawer<T> : PropertyDrawer where T : Enum
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            int currentValue = property.intValue;
            T enumVal = (T)Enum.ToObject(typeof(T), currentValue);
            T nextVal = (T)EditorGUI.EnumPopup(position, label, enumVal);
            property.intValue = Convert.ToInt32(nextVal);
            EditorGUI.EndProperty();
        }
    }
}
