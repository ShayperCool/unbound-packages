#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Tilemaps;

namespace UnityEditor.Tilemaps
{
    internal static class GameObjectCreation
    {
        private static GameObject CreateTilemapGameObject(
            string name,
            GridLayout.CellLayout layout,
            Vector3 cellSize,
            GridLayout.CellSwizzle swizzle,
            MenuCommand menuCommand)
        {
            GameObject parent = menuCommand != null ? menuCommand.context as GameObject : null;
            Grid grid = parent != null ? parent.GetComponentInParent<Grid>() : null;
            if (grid == null)
            {
                GameObject gridGo = ObjectFactory.CreateGameObject("Grid", typeof(Grid));
                grid = gridGo.GetComponent<Grid>();
                grid.cellLayout = layout;
                grid.cellSize = cellSize;
                grid.cellSwizzle = swizzle;
                parent = gridGo;
            }

            GameObject tilemapGo = ObjectFactory.CreateGameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            tilemapGo.transform.SetParent(parent.transform, false);
            Tilemap tilemap = tilemapGo.GetComponent<Tilemap>();
            TilemapRenderer renderer = tilemapGo.GetComponent<TilemapRenderer>();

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

            Selection.activeGameObject = tilemapGo;
            return tilemapGo;
        }

        [MenuItem("GameObject/2D Object/Tilemap/Rectangular", false, 1)]
        private static void CreateRectangularTilemap(MenuCommand menuCommand)
        {
            CreateTilemapGameObject("Tilemap", GridLayout.CellLayout.Rectangle, new Vector3(1f, 1f, 0f), GridLayout.CellSwizzle.XYZ, menuCommand);
        }

        [MenuItem("GameObject/2D Object/Tilemap/Hexagonal Flat Top", false, 2)]
        private static void CreateHexagonalFlatTopTilemap(MenuCommand menuCommand)
        {
            CreateTilemapGameObject("Tilemap", GridLayout.CellLayout.Hexagon, new Vector3(0.8659766f, 1f, 1f), GridLayout.CellSwizzle.YXZ, menuCommand);
        }

        [MenuItem("GameObject/2D Object/Tilemap/Hexagonal Point Top", false, 3)]
        private static void CreateHexagonalPointTopTilemap(MenuCommand menuCommand)
        {
            CreateTilemapGameObject("Tilemap", GridLayout.CellLayout.Hexagon, new Vector3(0.8659766f, 1f, 1f), GridLayout.CellSwizzle.XYZ, menuCommand);
        }

        [MenuItem("GameObject/2D Object/Tilemap/Isometric", false, 4)]
        private static void CreateIsometricTilemap(MenuCommand menuCommand)
        {
            CreateTilemapGameObject("Tilemap", GridLayout.CellLayout.Isometric, new Vector3(1f, 0.5f, 1f), GridLayout.CellSwizzle.XYZ, menuCommand);
        }

        [MenuItem("GameObject/2D Object/Tilemap/Isometric Z as Y", false, 5)]
        private static void CreateIsometricZAsYTilemap(MenuCommand menuCommand)
        {
            CreateTilemapGameObject("Tilemap", GridLayout.CellLayout.IsometricZAsY, new Vector3(1f, 0.5f, 1f), GridLayout.CellSwizzle.XYZ, menuCommand);
        }
    }
}
#endif
