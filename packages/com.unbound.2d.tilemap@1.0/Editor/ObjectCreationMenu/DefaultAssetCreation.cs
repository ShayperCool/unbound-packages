#if UNITY_EDITOR
using System;
using UnityEditor.PackageManager.UI;
using UnityEditor.ProjectWindowCallback;
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    internal static class DefaultAssetCreation
    {
        internal class CreateAssetEndNameEditAction : EndNameEditAction
        {
            public override void Action(int instanceId, string pathName, string resourceFile)
            {
                AssetDatabase.Refresh();
            }
        }

        internal class DuplicateWhiteboxPaletteEndNameEditAction : EndNameEditAction
        {
            public string path;

            [NonSerialized]
            public Sample sample;

            public override void Action(int instanceId, string pathName, string resourceFile)
            {
                AssetDatabase.Refresh();
            }
        }

        [MenuItem("Assets/Create/2D/Tile Palette/Rectangular", false, 1)]
        private static void CreateRectangularPalette()
        {
            GridPaletteUtility.CreateNewPalette(
                GridPaletteUtility.GetActiveFolderPath(),
                "Rectangular Palette",
                GridLayout.CellLayout.Rectangle,
                GridPalette.CellSizing.Automatic,
                new Vector3(1f, 1f, 0f),
                GridLayout.CellSwizzle.XYZ);
        }

        [MenuItem("Assets/Create/2D/Tile Palette/Hexagonal Flat Top", false, 2)]
        private static void CreateHexagonalFlatTopPalette()
        {
            GridPaletteUtility.CreateNewPalette(
                GridPaletteUtility.GetActiveFolderPath(),
                "Hexagonal Flat Top Palette",
                GridLayout.CellLayout.Hexagon,
                GridPalette.CellSizing.Manual,
                new Vector3(0.8659766f, 1f, 1f),
                GridLayout.CellSwizzle.YXZ);
        }

        [MenuItem("Assets/Create/2D/Tile Palette/Hexagonal Point Top", false, 3)]
        private static void CreateHexagonalPointTopPalette()
        {
            GridPaletteUtility.CreateNewPalette(
                GridPaletteUtility.GetActiveFolderPath(),
                "Hexagonal Point Top Palette",
                GridLayout.CellLayout.Hexagon,
                GridPalette.CellSizing.Manual,
                new Vector3(0.8659766f, 1f, 1f),
                GridLayout.CellSwizzle.XYZ);
        }

        [MenuItem("Assets/Create/2D/Tile Palette/Isometric", false, 4)]
        private static void CreateIsometricPalette()
        {
            GridPaletteUtility.CreateNewPalette(
                GridPaletteUtility.GetActiveFolderPath(),
                "Isometric Palette",
                GridLayout.CellLayout.Isometric,
                GridPalette.CellSizing.Manual,
                new Vector3(1f, 0.5f, 1f),
                GridLayout.CellSwizzle.XYZ);
        }
    }
}
#endif
