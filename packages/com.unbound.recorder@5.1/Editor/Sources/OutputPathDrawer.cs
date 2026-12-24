// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder
{
    [CustomPropertyDrawer(typeof(OutputPath))]
    internal class OutputPathDrawer : TargetedPropertyDrawer<OutputPath>
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            Initialize(property);
            EditorGUI.BeginProperty(position, label, property);

            var rootProp = property.FindPropertyRelative("m_Root");
            var leafProp = property.FindPropertyRelative("m_Leaf");
            var forceProp = property.FindPropertyRelative("m_ForceAssetFolder");

            var contentRect = EditorGUI.PrefixLabel(position, label);
            float rootWidth = Mathf.Min(120.0f, contentRect.width * 0.4f);
            var rootRect = new Rect(contentRect.x, contentRect.y, rootWidth, contentRect.height);
            var leafRect = new Rect(contentRect.x + rootWidth + 4.0f, contentRect.y, Mathf.Max(20.0f, contentRect.width - rootWidth - 4.0f), contentRect.height);

            if (rootProp != null)
            {
                bool forced = forceProp != null && forceProp.boolValue;
                EditorGUI.BeginDisabledGroup(forced);
                EditorGUI.PropertyField(rootRect, rootProp, GUIContent.none);
                EditorGUI.EndDisabledGroup();
            }

            if (leafProp != null)
                EditorGUI.PropertyField(leafRect, leafProp, GUIContent.none);

            EditorGUI.EndProperty();
        }
    }
}
