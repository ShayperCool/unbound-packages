using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TerrainGroup))]
internal class TerrainGroupInspector : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        TerrainGroup group = (TerrainGroup)target;
        if (GUILayout.Button("Update Child Terrains"))
            group.UpdateChildTerrains();
    }
}
