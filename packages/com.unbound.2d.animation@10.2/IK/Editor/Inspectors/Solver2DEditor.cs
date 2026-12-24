using UnityEditor;
using UnityEngine.U2D.IK;

namespace UnityEditor.U2D.IK
{
    [CustomEditor(typeof(Solver2D))]
    [CanEditMultipleObjects]
    public abstract class Solver2DEditor : Editor
    {
        private SerializedProperty m_ConstrainRotationProperty;
        private SerializedProperty m_SolveFromDefaultPoseProperty;
        private SerializedProperty m_WeightProperty;

        protected virtual void OnEnable()
        {
            if (serializedObject != null)
            {
                m_ConstrainRotationProperty = serializedObject.FindProperty("m_ConstrainRotation");
                m_SolveFromDefaultPoseProperty = serializedObject.FindProperty("m_SolveFromDefaultPose");
                m_WeightProperty = serializedObject.FindProperty("m_Weight");
            }
        }

        protected void DrawCommonSolverInspector()
        {
            if (m_ConstrainRotationProperty != null)
                EditorGUILayout.PropertyField(m_ConstrainRotationProperty);
            if (m_SolveFromDefaultPoseProperty != null)
                EditorGUILayout.PropertyField(m_SolveFromDefaultPoseProperty);
            if (m_WeightProperty != null)
                EditorGUILayout.PropertyField(m_WeightProperty);
        }
    }
}
