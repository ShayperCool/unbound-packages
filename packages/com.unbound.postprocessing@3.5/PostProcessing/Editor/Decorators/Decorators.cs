using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace UnityEditor.Rendering.PostProcessing
{
    [Decorator(typeof(ColorUsageAttribute))]
    sealed class ColorUsageDecorator : AttributeDecorator
    {
        public override bool OnGUI(SerializedProperty property, SerializedProperty overrideState, GUIContent title, Attribute attribute)
        {
            if (property.propertyType != SerializedPropertyType.Color)
                return false;
            var attr = (ColorUsageAttribute)attribute;
            property.colorValue = EditorGUILayout.ColorField(title, property.colorValue, true, attr.showAlpha, attr.hdr);
            return true;
        }
    }

    [Decorator(typeof(UnityEngine.Rendering.PostProcessing.MinAttribute))]
    sealed class MinDecorator : AttributeDecorator
    {
        public override bool OnGUI(SerializedProperty property, SerializedProperty overrideState, GUIContent title, Attribute attribute)
        {
            var attr = (UnityEngine.Rendering.PostProcessing.MinAttribute)attribute;
            if (property.propertyType == SerializedPropertyType.Float)
            {
                float v = EditorGUILayout.FloatField(title, property.floatValue);
                property.floatValue = Mathf.Max(v, attr.min);
                return true;
            }
            if (property.propertyType == SerializedPropertyType.Integer)
            {
                int v = EditorGUILayout.IntField(title, property.intValue);
                property.intValue = Mathf.Max(v, (int)attr.min);
                return true;
            }
            return false;
        }
    }

    [Decorator(typeof(MaxAttribute))]
    sealed class MaxDecorator : AttributeDecorator
    {
        public override bool OnGUI(SerializedProperty property, SerializedProperty overrideState, GUIContent title, Attribute attribute)
        {
            var attr = (MaxAttribute)attribute;
            if (property.propertyType == SerializedPropertyType.Float)
            {
                float v = EditorGUILayout.FloatField(title, property.floatValue);
                property.floatValue = Mathf.Min(v, attr.max);
                return true;
            }
            if (property.propertyType == SerializedPropertyType.Integer)
            {
                int v = EditorGUILayout.IntField(title, property.intValue);
                property.intValue = Mathf.Min(v, (int)attr.max);
                return true;
            }
            return false;
        }
    }

    [Decorator(typeof(MinMaxAttribute))]
    sealed class MinMaxDecorator : AttributeDecorator
    {
        public override bool OnGUI(SerializedProperty property, SerializedProperty overrideState, GUIContent title, Attribute attribute)
        {
            if (property.propertyType != SerializedPropertyType.Vector2)
                return false;
            var attr = (MinMaxAttribute)attribute;
            Vector2 v = property.vector2Value;
            float x = v.x;
            float y = v.y;
            EditorGUILayout.MinMaxSlider(title, ref x, ref y, attr.min, attr.max);
            property.vector2Value = new Vector2(x, y);
            return true;
        }
    }

    [Decorator(typeof(RangeAttribute))]
    sealed class RangeDecorator : AttributeDecorator
    {
        public override bool OnGUI(SerializedProperty property, SerializedProperty overrideState, GUIContent title, Attribute attribute)
        {
            var attr = (RangeAttribute)attribute;
            if (property.propertyType == SerializedPropertyType.Float)
            {
                property.floatValue = EditorGUILayout.Slider(title, property.floatValue, attr.min, attr.max);
                return true;
            }
            if (property.propertyType == SerializedPropertyType.Integer)
            {
                property.intValue = EditorGUILayout.IntSlider(title, property.intValue, (int)attr.min, (int)attr.max);
                return true;
            }
            return false;
        }
    }
}
