#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor.Overlays;
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    public class GridPaintPaletteWindow : EditorWindow, ISupportsOverlays
    {
        private static readonly List<GridPaintPaletteWindow> s_Instances = new List<GridPaintPaletteWindow>();

        public static bool isActive => s_Instances.Count > 0;

        public GridPaintPaletteWindow()
        {
        }

        [MenuItem("Window/2D/Tile Palette", false, 2)]
        internal static void OpenTilemapPalette()
        {
            GridPaintPaletteWindow window = GetWindow<GridPaintPaletteWindow>();
            window.titleContent = new GUIContent("Tile Palette");
            window.Show();
        }

        private void OnEnable()
        {
            if (!s_Instances.Contains(this))
                s_Instances.Add(this);
            GridPaintingState.RegisterPainterInterest(this);
        }

        private void OnDisable()
        {
            s_Instances.Remove(this);
            GridPaintingState.UnregisterPainterInterest(this);
        }

        private void CreateGUI()
        {
            rootVisualElement.AddToClassList("tile-palette-window");
            rootVisualElement.Add(new TilePaletteElement());
        }
    }
}
#endif
