using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;

namespace UnityEditor.U2D
{
    [CustomEditor(typeof(UnityEngine.U2D.SpriteShape))]
    [CanEditMultipleObjects]
    internal class SpriteShapeEditor : Editor
    {
        [SerializeField]
        private float m_PreviewAngle = 0f;

        [SerializeField]
        private int m_SelectedIndex;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawDefaultInspector();
            serializedObject.ApplyModifiedProperties();
        }
    }
}
