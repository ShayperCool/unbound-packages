using UnityEngine;
using UnityEngine.Splines;

namespace UnityEditor.Splines
{
    [CustomPropertyDrawer(typeof(SplineIndexAttribute))]
    public class SplineIndexPropertyDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUIUtility.singleLineHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            int splineCount = 0;
            if (attribute is SplineIndexAttribute attr && !string.IsNullOrEmpty(attr.SplineContainerProperty))
            {
                var containerProp = property.serializedObject.FindProperty(attr.SplineContainerProperty);
                if (containerProp != null && containerProp.objectReferenceValue is ISplineContainer container && container.Splines != null)
                    splineCount = container.Splines.Count;
            }
            SplineGUI.SplineIndexField(position, property, label, splineCount);
        }
    }
}
