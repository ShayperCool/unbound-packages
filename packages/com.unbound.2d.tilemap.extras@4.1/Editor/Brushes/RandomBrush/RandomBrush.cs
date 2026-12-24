// Clean-room implementation for Unbound (MIT License).
// Copyright (c) Unbound Contributors

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace UnityEditor.Tilemaps
{
    [CustomGridBrush(false, false, false, "Random Brush")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.tilemap.extras@latest/index.html?subfolder=/manual/RandomBrush.html")]
    public class RandomBrush : GridBrush
    {
        [Serializable]
        public struct RandomTileSet
        {
            public TileBase[] randomTiles;
        }

        [Serializable]
        public struct RandomTileChangeDataSet
        {
            public TileChangeData[] randomTileChangeData;
        }

        public Vector3Int randomTileSetSize = Vector3Int.one;
        public RandomTileSet[] randomTileSets;
        public RandomTileChangeDataSet[] randomTileChangeDataSets;
        public bool pickRandomTiles;
        public bool addToRandomTiles;

        private void OnEnable()
        {
            MigrateLegacySetsIfNeeded(true);
        }

        private void MigrateLegacySetsIfNeeded(bool allowLengthReplace)
        {
            if (randomTileSets == null || randomTileSets.Length == 0)
                return;

            bool needsFullCreate = randomTileChangeDataSets == null
                || randomTileChangeDataSets.Length == 0
                || (allowLengthReplace && randomTileChangeDataSets.Length != randomTileSets.Length);

            if (needsFullCreate)
                randomTileChangeDataSets = new RandomTileChangeDataSet[randomTileSets.Length];
            else if (randomTileChangeDataSets.Length != randomTileSets.Length)
                return;

            for (int i = 0; i < randomTileSets.Length; i++)
            {
                if (!needsFullCreate && randomTileChangeDataSets[i].randomTileChangeData != null)
                    continue;

                TileBase[] src = randomTileSets[i].randomTiles;
                if (src == null)
                {
                    randomTileChangeDataSets[i].randomTileChangeData = Array.Empty<TileChangeData>();
                    continue;
                }

                TileChangeData[] dst = new TileChangeData[src.Length];
                for (int j = 0; j < src.Length; j++)
                {
                    dst[j] = new TileChangeData(Vector3Int.zero, src[j], Color.white, Matrix4x4.identity);
                }
                randomTileChangeDataSets[i].randomTileChangeData = dst;
            }
        }

        public override void Paint(GridLayout grid, GameObject brushTarget, Vector3Int position)
        {
            MigrateLegacySetsIfNeeded(false);

            if (randomTileChangeDataSets == null || randomTileChangeDataSets.Length == 0)
            {
                base.Paint(grid, brushTarget, position);
                return;
            }

            if (brushTarget == null)
                return;

            Tilemap tilemap = brushTarget.GetComponent<Tilemap>();
            if (tilemap == null)
                return;

            int stepX = Math.Max(1, randomTileSetSize.x);
            int stepY = Math.Max(1, randomTileSetSize.y);
            int stepZ = Math.Max(1, randomTileSetSize.z);

            Vector3Int min = position - pivot;
            Vector3Int max = min + size;

            List<TileChangeData> changes = new List<TileChangeData>();
            for (int z = min.z; z < max.z; z += stepZ)
            {
                for (int y = min.y; y < max.y; y += stepY)
                {
                    for (int x = min.x; x < max.x; x += stepX)
                    {
                        int chosen = UnityEngine.Random.Range(0, randomTileChangeDataSets.Length);
                        TileChangeData[] setData = randomTileChangeDataSets[chosen].randomTileChangeData;
                        if (setData == null || setData.Length == 0)
                            continue;

                        int cellIdx = 0;
                        for (int cz = 0; cz < stepZ; cz++)
                        {
                            for (int cy = 0; cy < stepY; cy++)
                            {
                                for (int cx = 0; cx < stepX; cx++)
                                {
                                    if (cellIdx >= setData.Length)
                                        break;
                                    TileChangeData entry = setData[cellIdx++];
                                    entry.position = new Vector3Int(x + cx, y + cy, z + cz);
                                    changes.Add(entry);
                                }
                            }
                        }
                    }
                }
            }

            if (changes.Count > 0)
            {
                tilemap.SetTiles(changes.ToArray(), false);
            }
        }

        public override void Pick(GridLayout gridLayout, GameObject brushTarget, BoundsInt bounds, Vector3Int pickStart)
        {
            base.Pick(gridLayout, brushTarget, bounds, pickStart);
            if (!pickRandomTiles || brushTarget == null)
                return;

            Tilemap tilemap = brushTarget.GetComponent<Tilemap>();
            if (tilemap == null)
                return;

            int stepX = Math.Max(1, randomTileSetSize.x);
            int stepY = Math.Max(1, randomTileSetSize.y);
            int stepZ = Math.Max(1, randomTileSetSize.z);
            int cellsPerSet = stepX * stepY * stepZ;

            List<RandomTileSet> tileSets = new List<RandomTileSet>();
            List<RandomTileChangeDataSet> changeSets = new List<RandomTileChangeDataSet>();

            if (addToRandomTiles)
            {
                if (randomTileSets != null)
                    tileSets.AddRange(randomTileSets);
                if (randomTileChangeDataSets != null)
                    changeSets.AddRange(randomTileChangeDataSets);
            }

            for (int z = bounds.zMin; z < bounds.zMax; z += stepZ)
            {
                for (int y = bounds.yMin; y < bounds.yMax; y += stepY)
                {
                    for (int x = bounds.xMin; x < bounds.xMax; x += stepX)
                    {
                        TileBase[] tiles = new TileBase[cellsPerSet];
                        TileChangeData[] data = new TileChangeData[cellsPerSet];
                        int idx = 0;
                        for (int cz = 0; cz < stepZ; cz++)
                        {
                            for (int cy = 0; cy < stepY; cy++)
                            {
                                for (int cx = 0; cx < stepX; cx++)
                                {
                                    Vector3Int pos = new Vector3Int(x + cx, y + cy, z + cz);
                                    TileBase t = tilemap.GetTile(pos);
                                    tiles[idx] = t;
                                    data[idx] = new TileChangeData(
                                        new Vector3Int(cx, cy, cz),
                                        t,
                                        tilemap.GetColor(pos),
                                        tilemap.GetTransformMatrix(pos));
                                    idx++;
                                }
                            }
                        }

                        tileSets.Add(new RandomTileSet { randomTiles = tiles });
                        changeSets.Add(new RandomTileChangeDataSet { randomTileChangeData = data });
                    }
                }
            }

            randomTileSets = tileSets.ToArray();
            randomTileChangeDataSets = changeSets.ToArray();
        }
    }

    [CustomEditor(typeof(RandomBrush))]
    public class RandomBrushEditor : GridBrushEditor
    {
        private Texture2D m_Icon;

        public override Texture2D icon
        {
            get
            {
                if (m_Icon == null)
                {
                    string file = EditorGUIUtility.isProSkin ? "d_RandomBrush.png" : "RandomBrush.png";
                    m_Icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Packages/com.unbound.2d.tilemap.extras/Editor/Brushes/RandomBrush/" + file);
                }
                return m_Icon;
            }
        }

        public override void OnPaintInspectorGUI()
        {
            OnInspectorGUI();
        }

        public override void PaintPreview(GridLayout grid, GameObject brushTarget, Vector3Int position)
        {
            base.PaintPreview(grid, brushTarget, position);
        }

        public override void ClearPreview()
        {
            base.ClearPreview();
        }

        public override Texture2D RenderStaticPreview(string assetPath, UnityEngine.Object[] subAssets, int width, int height)
        {
            return icon != null ? icon : base.RenderStaticPreview(assetPath, subAssets, width, height);
        }
    }
}
