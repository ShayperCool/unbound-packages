using System;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    public static class ReorderableListHelper
    {
        public static ReorderableList Create(SerializedObject obj, SerializedProperty property, bool draggable = true, bool displayHeader = false)
        {
            return new ReorderableList(obj, property, draggable, displayHeader, true, true);
        }
    }

    [Obsolete("This is now handled automatically in the inspector for WeightedTransformArray.", false)]
    public static class WeightedTransformHelper
    {
        public static ReorderableList CreateReorderableList(
            SerializedProperty property,
            ref WeightedTransformArray array,
            RangeAttribute range = null,
            bool draggable = true,
            bool displayHeader = false)
        {
            return new ReorderableList(property.serializedObject, property, draggable, displayHeader, true, true);
        }

        public static void WeightedTransformOnGUI(Rect rect, SerializedProperty property, RangeAttribute range = null)
        {
            if (property == null)
                return;

            EditorGUI.PropertyField(rect, property, GUIContent.none, true);
        }
    }
}
