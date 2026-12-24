using UnityEditor;
using UnityEngine.U2D.IK;

namespace UnityEditor.U2D.IK
{
    [CustomEditor(typeof(FabrikSolver2D))]
    [CanEditMultipleObjects]
    internal class FabrikSolver2DEditor : Solver2DEditor
    {
        private static readonly string[] s_ExcludedProperties =
        {
            "m_Script",
            "m_ConstrainRotation",
            "m_SolveFromDefaultPose",
            "m_Weight"
        };

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, s_ExcludedProperties);
            DrawCommonSolverInspector();
            serializedObject.ApplyModifiedProperties();
        }
    }
}
