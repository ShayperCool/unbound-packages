// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using UnityEditor;
using UnityEngine;

namespace Unity.Mathematics.Editor
{
    [CustomPropertyDrawer(typeof(quaternion))]
    internal class QuaternionDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUIUtility.singleLineHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            SerializedProperty valProp = property.FindPropertyRelative("value");
            if (valProp == null)
            {
                EditorGUI.PropertyField(position, property, label, true);
                return;
            }

            bool doNotNormalize = fieldInfo != null &&
                System.Attribute.IsDefined(fieldInfo, typeof(DoNotNormalizeAttribute), true);

            EditorGUI.BeginProperty(position, label, property);
            SerializedProperty px = valProp.FindPropertyRelative("x");
            SerializedProperty py = valProp.FindPropertyRelative("y");
            SerializedProperty pz = valProp.FindPropertyRelative("z");
            SerializedProperty pw = valProp.FindPropertyRelative("w");

            if (doNotNormalize)
            {
                Vector4 raw = new Vector4(px.floatValue, py.floatValue, pz.floatValue, pw.floatValue);
                EditorGUI.BeginChangeCheck();
                raw = EditorGUI.Vector4Field(position, label, raw);
                if (EditorGUI.EndChangeCheck())
                {
                    px.floatValue = raw.x;
                    py.floatValue = raw.y;
                    pz.floatValue = raw.z;
                    pw.floatValue = raw.w;
                }
            }
            else
            {
                quaternion q = new quaternion(px.floatValue, py.floatValue, pz.floatValue, pw.floatValue);
                float3 deg = math.degrees(math.EulerZXY(math.normalizesafe(q)));
                Vector3 euler = new Vector3(deg.x, deg.y, deg.z);
                EditorGUI.BeginChangeCheck();
                euler = EditorGUI.Vector3Field(position, label, euler);
                if (EditorGUI.EndChangeCheck())
                {
                    quaternion updated = quaternion.EulerZXY(math.radians(new float3(euler.x, euler.y, euler.z)));
                    px.floatValue = updated.value.x;
                    py.floatValue = updated.value.y;
                    pz.floatValue = updated.value.z;
                    pw.floatValue = updated.value.w;
                }
            }
            EditorGUI.EndProperty();
        }
    }
}
