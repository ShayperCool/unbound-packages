namespace UnityEditor.TerrainTools
{
    internal class NoiseWindow : EditorWindow
    {
        [MenuItem("Window/Terrain/Edit Noise", false, 3021)]
        private static void OpenWindow()
        {
            GetWindow<NoiseWindow>("Noise Editor");
        }
    }
}
