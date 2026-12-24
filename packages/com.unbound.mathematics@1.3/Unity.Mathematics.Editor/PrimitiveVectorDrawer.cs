// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using UnityEditor;
using UnityEngine;

namespace Unity.Mathematics.Editor
{
    [CustomPropertyDrawer(typeof(bool2))]
    [CustomPropertyDrawer(typeof(bool3))]
    [CustomPropertyDrawer(typeof(bool4))]
    [CustomPropertyDrawer(typeof(int2))]
    [CustomPropertyDrawer(typeof(int3))]
    [CustomPropertyDrawer(typeof(int4))]
    [CustomPropertyDrawer(typeof(uint2))]
    [CustomPropertyDrawer(typeof(uint3))]
    [CustomPropertyDrawer(typeof(uint4))]
    [CustomPropertyDrawer(typeof(float2))]
    [CustomPropertyDrawer(typeof(float3))]
    [CustomPropertyDrawer(typeof(float4))]
    [CustomPropertyDrawer(typeof(double2))]
    [CustomPropertyDrawer(typeof(double3))]
    [CustomPropertyDrawer(typeof(double4))]
    internal class PrimitiveVectorDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUIUtility.singleLineHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            position = EditorGUI.PrefixLabel(position, label);
            SerializedProperty iter = property.Copy();
            SerializedProperty end = property.GetEndProperty();
            int count = 0;
            if (iter.NextVisible(true))
            {
                SerializedProperty counter = iter.Copy();
                do
                {
                    if (SerializedProperty.EqualContents(counter, end)) break;
                    count++;
                } while (counter.NextVisible(false));
            }
            if (count > 0)
            {
                float fieldWidth = (position.width - (count - 1) * 4f) / count;
                Rect cell = new Rect(position.x, position.y, fieldWidth, position.height);
                float oldLabelWidth = EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth = 14f;
                int oldIndent = EditorGUI.indentLevel;
                EditorGUI.indentLevel = 0;
                for (int i = 0; i < count; i++)
                {
                    EditorGUI.PropertyField(cell, iter, new GUIContent(iter.displayName));
                    cell.x += fieldWidth + 4f;
                    iter.NextVisible(false);
                }
                EditorGUI.indentLevel = oldIndent;
                EditorGUIUtility.labelWidth = oldLabelWidth;
            }
            EditorGUI.EndProperty();
        }
    }
}
