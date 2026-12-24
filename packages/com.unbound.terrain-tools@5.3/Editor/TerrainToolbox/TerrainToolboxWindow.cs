namespace UnityEditor.TerrainTools
{
    internal class TerrainToolboxWindow : EditorWindow
    {
        [MenuItem("Window/Terrain/Terrain Toolbox", false, 3020)]
        private static void OpenWindow()
        {
            GetWindow<TerrainToolboxWindow>("Terrain Toolbox");
        }
    }
}
