using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;

[CustomEditor(typeof(SpriteShapeObjectPlacement))]
[CanEditMultipleObjects]
public class SpriteShapeObjectPlacementEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawDefaultInspector();
        serializedObject.ApplyModifiedProperties();
    }
}
