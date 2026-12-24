// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder
{
    internal abstract class TargetedPropertyDrawer<T> : PropertyDrawer where T : class
    {
        protected T target { get; private set; }

        protected virtual void Initialize(SerializedProperty prop)
        {
            target = SerializableObjHelper.GetTargetObjectOfProperty(prop) as T;
        }

        internal static float GetChildrenPropertyHeight(SerializedProperty property, string skipChildName = null)
        {
            if (property == null)
                return 0.0f;

            float totalHeight = 0.0f;
            var iter = property.Copy();
            var end = property.GetEndProperty();
            bool enterChildren = true;
            while (iter.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iter, end))
            {
                enterChildren = false;
                if (skipChildName != null && iter.name == skipChildName)
                    continue;
                if (totalHeight > 0.0f)
                    totalHeight += EditorGUIUtility.standardVerticalSpacing;
                totalHeight += EditorGUI.GetPropertyHeight(iter, true);
            }
            return totalHeight;
        }

        internal static void DrawChildrenProperties(Rect position, SerializedProperty property, string skipChildName = null)
        {
            if (property == null)
                return;

            float y = position.y;
            var iter = property.Copy();
            var end = property.GetEndProperty();
            bool enterChildren = true;
            while (iter.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iter, end))
            {
                enterChildren = false;
                if (skipChildName != null && iter.name == skipChildName)
                    continue;
                float h = EditorGUI.GetPropertyHeight(iter, true);
                var rect = new Rect(position.x, y, position.width, h);
                EditorGUI.PropertyField(rect, iter, true);
                y += h + EditorGUIUtility.standardVerticalSpacing;
            }
        }
    }
}
