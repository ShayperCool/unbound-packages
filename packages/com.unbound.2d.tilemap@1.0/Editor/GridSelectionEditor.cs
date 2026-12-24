#if UNITY_EDITOR
namespace UnityEditor.Tilemaps
{
    [CustomEditor(typeof(GridSelection))]
    internal class GridSelectionEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            GridBrushEditorBase editor = GridPaintingState.activeBrushEditor;
            if (editor != null)
                editor.OnSelectionInspectorGUI();
        }
    }
}
#endif
