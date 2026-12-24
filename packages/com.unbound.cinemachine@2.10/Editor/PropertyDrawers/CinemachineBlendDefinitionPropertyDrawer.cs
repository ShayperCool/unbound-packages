// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    [CustomPropertyDrawer(typeof(CinemachineBlendDefinitionPropertyAttribute))]
    internal sealed class CinemachineBlendDefinitionPropertyDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            SerializedProperty styleProp = property.FindPropertyRelative("m_Style");
            float h = EditorGUIUtility.singleLineHeight;
            if (styleProp != null && styleProp.intValue == (int)CinemachineBlendDefinition.Style.Custom)
                h += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            return h;
        }

        public override void OnGUI(Rect rect, SerializedProperty property, GUIContent label)
        {
            SerializedProperty styleProp = property.FindPropertyRelative("m_Style");
            SerializedProperty timeProp = property.FindPropertyRelative("m_Time");
            SerializedProperty curveProp = property.FindPropertyRelative("m_CustomCurve");

            Rect line = new Rect(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight);
            line = EditorGUI.PrefixLabel(line, label);
            int oldIndent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            bool isCut = styleProp != null && styleProp.intValue == (int)CinemachineBlendDefinition.Style.Cut;
            float styleWidth = isCut ? line.width : line.width * 0.65f;
            if (styleProp != null)
                EditorGUI.PropertyField(new Rect(line.x, line.y, styleWidth, line.height), styleProp, GUIContent.none);
            if (!isCut && timeProp != null)
                EditorGUI.PropertyField(new Rect(line.x + styleWidth + 4f, line.y, line.width - styleWidth - 4f, line.height), timeProp, GUIContent.none);

            if (styleProp != null && styleProp.intValue == (int)CinemachineBlendDefinition.Style.Custom && curveProp != null)
            {
                Rect curveRect = new Rect(line.x, line.y + EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing, line.width, EditorGUIUtility.singleLineHeight);
                EditorGUI.PropertyField(curveRect, curveProp, GUIContent.none);
            }

            EditorGUI.indentLevel = oldIndent;
        }
    }
}
