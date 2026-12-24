using UnityEngine;
using UnityEngine.Splines;

namespace UnityEditor.Splines
{
    public static class SplineGUI
    {
        public static int SplineIndexPopup(Rect rect, string label, int index, int splineCount)
        {
            if (splineCount <= 0)
            {
                EditorGUI.LabelField(rect, label, "No Splines");
                return -1;
            }

            var labels = new string[splineCount];
            for (int i = 0; i < splineCount; i++)
                labels[i] = $"Spline {i}";

            int clamped = Mathf.Clamp(index, 0, splineCount - 1);
            return EditorGUI.Popup(rect, label, clamped, labels);
        }

        public static void SplineIndexField(Rect rect, SerializedProperty property, GUIContent label, int splineCount)
        {
            if (property == null)
                return;
            EditorGUI.BeginProperty(rect, label, property);
            property.intValue = SplineIndexPopup(rect, label != null ? label.text : string.Empty, property.intValue, splineCount);
            EditorGUI.EndProperty();
        }

        public static void SplineIndexField<T>(Rect rect, SerializedProperty property, GUIContent label, T container)
            where T : ISplineContainer
        {
            int count = container?.Splines != null ? container.Splines.Count : 0;
            SplineIndexField(rect, property, label, count);
        }
    }

    public static class SplineGUILayout
    {
        public static int SplineIndexPopup(string label, int index, int splineCount)
        {
            var rect = EditorGUILayout.GetControlRect();
            return SplineGUI.SplineIndexPopup(rect, label, index, splineCount);
        }

        public static int SplineIndexPopup<T>(string label, int index, T container) where T : ISplineContainer
        {
            int count = container?.Splines != null ? container.Splines.Count : 0;
            return SplineIndexPopup(label, index, count);
        }

        public static void SplineIndexField(SerializedProperty property, int splineCount)
        {
            var rect = EditorGUILayout.GetControlRect();
            SplineGUI.SplineIndexField(rect, property, new GUIContent(property != null ? property.displayName : "Spline"), splineCount);
        }

        public static void SplineIndexField<T>(SerializedProperty property, T container) where T : ISplineContainer
        {
            int count = container?.Splines != null ? container.Splines.Count : 0;
            SplineIndexField(property, count);
        }

        public static bool EmbeddedSplineDataField(
            SplineContainer container,
            int index,
            EmbeddedSplineDataType type,
            string key)
        {
            return EmbeddedSplineDataField(new GUIContent(key ?? string.Empty), container, index, type, key);
        }

        public static bool EmbeddedSplineDataField(
            GUIContent label,
            SplineContainer container,
            int index,
            EmbeddedSplineDataType type,
            string key)
        {
            var prop = SerializedPropertyUtility.GetEmbeddedSplineDataProperty(container, index, type, key);
            if (prop == null)
                return false;
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(prop, label, true);
            if (EditorGUI.EndChangeCheck())
            {
                prop.serializedObject.ApplyModifiedProperties();
                return true;
            }
            return false;
        }
    }
}
