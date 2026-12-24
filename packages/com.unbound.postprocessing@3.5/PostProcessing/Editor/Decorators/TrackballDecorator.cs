using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace UnityEditor.Rendering.PostProcessing
{
    [Decorator(typeof(TrackballAttribute))]
    sealed class TrackballDecorator : AttributeDecorator
    {
        public override bool IsAutoProperty()
        {
            return false;
        }

        public override bool OnGUI(SerializedProperty property, SerializedProperty overrideState, GUIContent title, Attribute attribute)
        {
            if (property.propertyType != SerializedPropertyType.Vector4)
                return false;
            property.vector4Value = EditorGUILayout.Vector4Field(title, property.vector4Value);
            return true;
        }
    }
}
