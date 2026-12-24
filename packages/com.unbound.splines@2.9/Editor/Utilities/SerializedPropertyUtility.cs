using System.Collections.Generic;
using UnityEngine.Splines;

namespace UnityEditor.Splines
{
    public static class SerializedPropertyUtility
    {
        private static readonly Dictionary<SplineContainer, SerializedObject> s_SerializedObjects =
            new Dictionary<SplineContainer, SerializedObject>();

        public static SerializedObject GetSerializedObject(SplineContainer container)
        {
            if (container == null)
                return null;
            if (!s_SerializedObjects.TryGetValue(container, out var so) || so == null || so.targetObject == null)
            {
                so = new SerializedObject(container);
                s_SerializedObjects[container] = so;
            }
            return so;
        }

        public static SerializedProperty GetSplineSerializedProperty(SerializedObject splineContainer, int splineIndex)
        {
            if (splineContainer == null || splineIndex < 0)
                return null;
            var splinesProp = splineContainer.FindProperty("m_Splines");
            if (splinesProp == null || !splinesProp.isArray || splineIndex >= splinesProp.arraySize)
                return null;
            return splinesProp.GetArrayElementAtIndex(splineIndex);
        }

        public static SerializedProperty GetEmbeddedSplineDataProperty(
            SplineContainer container,
            int index,
            EmbeddedSplineDataType type,
            string key)
        {
            var so = GetSerializedObject(container);
            var sp = GetSplineSerializedProperty(so, index);
            return GetEmbeddedSplineDataProperty(sp, type, key);
        }

        public static SerializedProperty GetEmbeddedSplineDataProperty(
            SerializedProperty splineProperty,
            EmbeddedSplineDataType type,
            string key)
        {
            if (splineProperty == null || string.IsNullOrEmpty(key))
                return null;

            string dictName;
            switch (type)
            {
                case EmbeddedSplineDataType.Int: dictName = "m_IntData"; break;
                case EmbeddedSplineDataType.Float: dictName = "m_FloatData"; break;
                case EmbeddedSplineDataType.Float4: dictName = "m_Float4Data"; break;
                case EmbeddedSplineDataType.Object: dictName = "m_ObjectData"; break;
                default: return null;
            }

            var dictProp = splineProperty.FindPropertyRelative(dictName);
            var dataList = dictProp?.FindPropertyRelative("m_Data");
            if (dataList == null || !dataList.isArray)
                return null;

            for (int i = 0; i < dataList.arraySize; i++)
            {
                var elem = dataList.GetArrayElementAtIndex(i);
                var keyProp = elem.FindPropertyRelative("Key");
                if (keyProp != null && keyProp.stringValue == key)
                    return elem.FindPropertyRelative("Value");
            }
            return null;
        }

        public static void ClearPropertyCache()
        {
            s_SerializedObjects.Clear();
        }
    }
}
