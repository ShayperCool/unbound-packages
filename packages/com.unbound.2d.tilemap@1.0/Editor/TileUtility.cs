#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Tilemaps;

namespace UnityEditor.Tilemaps
{
    public class TileUtility
    {
        public TileUtility()
        {
        }

        public static Tile CreateDefaultTile()
        {
            return ObjectFactory.CreateInstance<Tile>();
        }

        [CreateTileFromPalette]
        public static TileBase DefaultTile(Sprite sprite)
        {
            Tile tile = CreateDefaultTile();
            if (sprite != null)
            {
                tile.name = sprite.name;
                tile.sprite = sprite;
            }
            tile.color = Color.white;
            return tile;
        }
    }
}
#endif
