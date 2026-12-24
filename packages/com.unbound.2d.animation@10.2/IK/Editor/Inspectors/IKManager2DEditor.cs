using UnityEditor;
using UnityEngine.U2D.IK;

namespace UnityEditor.U2D.IK
{
    [CustomEditor(typeof(IKManager2D))]
    [CanEditMultipleObjects]
    internal class IKManager2DEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawDefaultInspector();
            serializedObject.ApplyModifiedProperties();
        }
    }
}
