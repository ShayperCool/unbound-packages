// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using UnityEditor;
using UnityEngine;

namespace Unity.Mathematics.Editor
{
    [CustomPropertyDrawer(typeof(PostNormalizeAttribute))]
    internal class PostNormalizedVectorDrawer : PrimitiveVectorDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginChangeCheck();
            base.OnGUI(position, property, label);
            if (!EditorGUI.EndChangeCheck())
                return;

            SerializedProperty px = property.FindPropertyRelative("x");
            SerializedProperty py = property.FindPropertyRelative("y");
            SerializedProperty pz = property.FindPropertyRelative("z");
            SerializedProperty pw = property.FindPropertyRelative("w");
            if (px != null && py != null && px.propertyType == SerializedPropertyType.Float)
            {
                if (px.type == "double")
                {
                    double x = px.doubleValue;
                    double y = py.doubleValue;
                    double z = pz != null ? pz.doubleValue : 0.0;
                    double w = pw != null ? pw.doubleValue : 0.0;
                    double lenSq = x * x + y * y + z * z + w * w;
                    if (lenSq > math.DBL_MIN_NORMAL)
                    {
                        double inv = math.rsqrt(lenSq);
                        px.doubleValue = x * inv;
                        py.doubleValue = y * inv;
                        if (pz != null) pz.doubleValue = z * inv;
                        if (pw != null) pw.doubleValue = w * inv;
                    }
                }
                else
                {
                    float x = px.floatValue;
                    float y = py.floatValue;
                    float z = pz != null ? pz.floatValue : 0f;
                    float w = pw != null ? pw.floatValue : 0f;
                    float lenSq = x * x + y * y + z * z + w * w;
                    if (lenSq > math.FLT_MIN_NORMAL)
                    {
                        float inv = math.rsqrt(lenSq);
                        px.floatValue = x * inv;
                        py.floatValue = y * inv;
                        if (pz != null) pz.floatValue = z * inv;
                        if (pw != null) pw.floatValue = w * inv;
                    }
                }
            }
        }
    }
}
