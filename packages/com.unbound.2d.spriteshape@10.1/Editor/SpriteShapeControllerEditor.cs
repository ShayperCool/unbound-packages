using UnityEditor;
using UnityEditor.U2D.Common.Path;
using UnityEditor.U2D.SpriteShapeInternal;
using UnityEngine;
using UnityEngine.U2D;

namespace UnityEditor.U2D
{
    [CustomEditor(typeof(SpriteShapeController))]
    [CanEditMultipleObjects]
    internal class SpriteShapeControllerEditor : PathComponentEditor<CustomPath>
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DoEditButton<SpriteShapeEditorTool>(null, "Edit Spline");
            DoPathInspector<SpriteShapeEditorTool>();
            DrawDefaultInspector();
            serializedObject.ApplyModifiedProperties();
        }
    }
}
