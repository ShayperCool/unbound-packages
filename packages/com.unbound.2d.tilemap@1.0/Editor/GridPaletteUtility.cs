#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace UnityEditor.Tilemaps
{
    public static class GridPaletteUtility
    {
        internal enum GridPaletteType
        {
            Rectangle = 0,
            HexagonalFlatTop = 1,
            HexagonalPointTop = 2,
            Isometric = 3,
            IsometricZAsY = 4
        }

        public static GameObject CreateNewPalette(
            string folderPath,
            string name,
            GridLayout.CellLayout layout,
            GridPalette.CellSizing cellSizing,
            Vector3 cellSize,
            GridLayout.CellSwizzle swizzle)
        {
            return CreateNewPalette(
                folderPath,
                name,
                layout,
                cellSizing,
                cellSize,
                swizzle,
                TransparencySortMode.Default,
                new Vector3(0f, 0f, 1f));
        }

        public static GameObject CreateNewPalette(
            string folderPath,
            string name,
            GridLayout.CellLayout layout,
            GridPalette.CellSizing cellSizing,
            Vector3 cellSize,
            GridLayout.CellSwizzle swizzle,
            TransparencySortMode sortMode,
            Vector3 sortAxis)
        {
            if (string.IsNullOrEmpty(folderPath))
                return null;

            string safeName = string.IsNullOrEmpty(name) ? "New Palette" : name;
            string assetPath = AssetDatabase.GenerateUniqueAssetPath(folderPath.TrimEnd('/') + "/" + safeName + ".prefab");

            GameObject rootGo = new GameObject(safeName);
            try
            {
                Grid grid = rootGo.AddComponent<Grid>();
                grid.cellSize = cellSize;
                grid.cellLayout = layout;
                grid.cellSwizzle = swizzle;

                GameObject layerGo = new GameObject("Layer1");
                layerGo.transform.SetParent(rootGo.transform, false);
                Tilemap tilemap = layerGo.AddComponent<Tilemap>();
                TilemapRenderer renderer = layerGo.AddComponent<TilemapRenderer>();

                if (layout == GridLayout.CellLayout.Hexagon)
                {
                    tilemap.tileAnchor = Vector3.zero;
                }
                else if (layout == GridLayout.CellLayout.Isometric)
                {
                    renderer.sortOrder = TilemapRenderer.SortOrder.TopRight;
                }
                else if (layout == GridLayout.CellLayout.IsometricZAsY)
                {
                    renderer.sortOrder = TilemapRenderer.SortOrder.TopRight;
                    renderer.mode = TilemapRenderer.Mode.Individual;
                }

                GameObject prefabAsset = PrefabUtility.SaveAsPrefabAsset(rootGo, assetPath);
                if (prefabAsset != null)
                {
                    GridPalette paletteSettings = ScriptableObject.CreateInstance<GridPalette>();
                    paletteSettings.name = "Palette Settings";
                    paletteSettings.cellSizing = cellSizing;
                    paletteSettings.transparencySortMode = sortMode;
                    paletteSettings.transparencySortAxis = sortAxis;

                    AssetDatabase.AddObjectToAsset(paletteSettings, prefabAsset);
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                    GridPaintingState.FlushCache();
                    return AssetDatabase.LoadAssetAtPath<GameObject>(assetPath) ?? prefabAsset;
                }
                return null;
            }
            finally
            {
                Object.DestroyImmediate(rootGo);
            }
        }

        public static GameObject CreateNewPaletteAtCurrentFolder(
            string name,
            GridLayout.CellLayout layout,
            GridPalette.CellSizing cellSizing,
            Vector3 cellSize,
            GridLayout.CellSwizzle swizzle)
        {
            return CreateNewPaletteAtCurrentFolder(
                name,
                layout,
                cellSizing,
                cellSize,
                swizzle,
                TransparencySortMode.Default,
                new Vector3(0f, 0f, 1f));
        }

        public static GameObject CreateNewPaletteAtCurrentFolder(
            string name,
            GridLayout.CellLayout layout,
            GridPalette.CellSizing cellSizing,
            Vector3 cellSize,
            GridLayout.CellSwizzle swizzle,
            TransparencySortMode sortMode,
            Vector3 sortAxis)
        {
            string defaultFolder = GetActiveFolderPath();
            string selectedFolder = EditorUtility.SaveFolderPanel("Create palette into folder", defaultFolder, "");
            if (string.IsNullOrEmpty(selectedFolder))
                return null;

            string projectAssetsPath = Path.GetFullPath(Application.dataPath).Replace('\\', '/').TrimEnd('/');
            string fullSelected = Path.GetFullPath(selectedFolder).Replace('\\', '/').TrimEnd('/');
            bool isExactAssets = string.Equals(fullSelected, projectAssetsPath, StringComparison.OrdinalIgnoreCase);
            bool isUnderAssets = fullSelected.StartsWith(projectAssetsPath + "/", StringComparison.OrdinalIgnoreCase);
            if (!isExactAssets && !isUnderAssets)
                return null;

            string relativeFolder = isExactAssets ? "Assets" : ("Assets" + fullSelected.Substring(projectAssetsPath.Length));
            return CreateNewPalette(relativeFolder, name, layout, cellSizing, cellSize, swizzle, sortMode, sortAxis);
        }

        internal static string GetActiveFolderPath()
        {
            if (Selection.activeObject != null)
            {
                string path = AssetDatabase.GetAssetPath(Selection.activeObject);
                if (!string.IsNullOrEmpty(path))
                {
                    if (AssetDatabase.IsValidFolder(path))
                        return path;
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir))
                        return dir.Replace('\\', '/');
                }
            }
            return "Assets";
        }
    }
}
#endif
