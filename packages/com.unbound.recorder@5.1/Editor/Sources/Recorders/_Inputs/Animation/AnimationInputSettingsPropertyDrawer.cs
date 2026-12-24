// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder.Input
{
    [CustomPropertyDrawer(typeof(AnimationInputSettings))]
    internal class AnimationInputSettingsPropertyDrawer : InputPropertyDrawer<AnimationInputSettings>
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float childrenHeight = GetChildrenPropertyHeight(property);
            float baseHeight = EditorGUIUtility.singleLineHeight;
            return childrenHeight > 0.0f
                ? baseHeight + EditorGUIUtility.standardVerticalSpacing + childrenHeight
                : baseHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            Initialize(property);
            EditorGUI.BeginProperty(position, label, property);

            var goRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            if (target != null)
            {
                var current = target.gameObject;
                var next = EditorGUI.ObjectField(goRect, "GameObject", current, typeof(GameObject), true) as GameObject;
                if (next != current)
                    target.gameObject = next;
            }

            float offset = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            var restRect = new Rect(position.x, position.y + offset, position.width, Mathf.Max(0.0f, position.height - offset));
            DrawChildrenProperties(restRect, property);
            EditorGUI.EndProperty();
        }
    }
}
