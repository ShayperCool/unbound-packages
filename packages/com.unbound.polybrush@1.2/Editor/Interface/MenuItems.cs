// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;

namespace UnityEditor.Polybrush
{
    internal static class MenuItems
    {
        [MenuItem("Tools/Polybrush/Polybrush Window", false, 10)]
        internal static void OpenPolybrushWindow()
        {
            PolybrushEditor.MenuOpenWindow();
        }

        [MenuItem("Tools/Polybrush/Bake Vertex Streams", false, 20)]
        internal static void OpenBakeVertexStreams()
        {
            BakeAdditionalVertexStreams.OpenWindow();
        }

        [MenuItem("Tools/Polybrush/Next Brush Mode", false, 40)]
        internal static void NextBrushMode()
        {
            if (PolybrushEditor.instance != null)
                PolybrushEditor.instance.CycleBrushTool(1);
        }

        [MenuItem("Tools/Polybrush/Previous Brush Mode", false, 41)]
        internal static void PreviousBrushMode()
        {
            if (PolybrushEditor.instance != null)
                PolybrushEditor.instance.CycleBrushTool(-1);
        }
    }
}
