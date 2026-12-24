using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    public static class OptimizeHeightRange
    {
        public static void GetTerrainHeightRange(out float minHeight, out float maxHeight, params TerrainData[] terrainDatas)
        {
            minHeight = float.MaxValue;
            maxHeight = float.MinValue;
            bool foundAny = false;

            if (terrainDatas != null)
            {
                for (int i = 0; i < terrainDatas.Length; i++)
                {
                    TerrainData td = terrainDatas[i];
                    if (td == null)
                        continue;

                    int res = td.heightmapResolution;
                    if (res <= 0)
                        continue;

                    float[,] heights = td.GetHeights(0, 0, res, res);
                    for (int y = 0; y < res; y++)
                    {
                        for (int x = 0; x < res; x++)
                        {
                            float h = heights[y, x];
                            if (h < minHeight) minHeight = h;
                            if (h > maxHeight) maxHeight = h;
                            foundAny = true;
                        }
                    }
                }
            }

            if (!foundAny)
            {
                minHeight = 0f;
                maxHeight = 0f;
            }
        }

        public static void RemapTerrainHeights(Terrain targetTerrain, int heightMapMin, int heightMapMax)
        {
            if (targetTerrain == null || targetTerrain.terrainData == null)
                return;

            if (heightMapMax <= heightMapMin)
                return;

            TerrainData td = targetTerrain.terrainData;
            int res = td.heightmapResolution;
            float oldMinY = targetTerrain.transform.position.y;
            float oldScaleY = td.size.y;
            float newScaleY = heightMapMax - heightMapMin;

            float[,] heights = td.GetHeights(0, 0, res, res);
            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float worldY = oldMinY + heights[y, x] * oldScaleY;
                    heights[y, x] = Mathf.Clamp01((worldY - heightMapMin) / newScaleY);
                }
            }

            Undo.RecordObject(targetTerrain.transform, "Remap Terrain Heights");
            Undo.RegisterCompleteObjectUndo(td, "Remap Terrain Heights");

            Vector3 pos = targetTerrain.transform.position;
            pos.y = heightMapMin;
            targetTerrain.transform.position = pos;

            Vector3 size = td.size;
            size.y = newScaleY;
            td.size = size;
            td.SetHeights(0, 0, heights);
        }

        public static void OptimizeSelectedTerrains(float padBottom = 0.025f, float padTop = 0.025f)
        {
            List<Terrain> terrains = GatherSelectedTerrains();
            if (terrains.Count == 0)
                return;

            float baseMinY = float.MaxValue;
            float baseMaxY = float.MinValue;
            for (int i = 0; i < terrains.Count; i++)
            {
                TerrainData td = terrains[i].terrainData;
                GetTerrainHeightRange(out float tileMin, out float tileMax, td);
                float posY = terrains[i].transform.position.y;
                float sizeY = td.size.y;
                float lo = posY + tileMin * sizeY;
                float hi = posY + tileMax * sizeY;
                if (lo < baseMinY) baseMinY = lo;
                if (hi > baseMaxY) baseMaxY = hi;
            }

            float span = Mathf.Max(baseMaxY - baseMinY, 1f);
            int newMin = Mathf.FloorToInt(baseMinY - span * Mathf.Max(padBottom, 0f));
            int newMax = Mathf.CeilToInt(baseMaxY + span * Mathf.Max(padTop, 0f));
            if (newMax <= newMin) newMax = newMin + 1;

            for (int i = 0; i < terrains.Count; i++)
                RemapTerrainHeights(terrains[i], newMin, newMax);
        }

        public static void RemapSelectedTerrains(int minY, int maxY)
        {
            List<Terrain> terrains = GatherSelectedTerrains();
            for (int i = 0; i < terrains.Count; i++)
                RemapTerrainHeights(terrains[i], minY, maxY);
        }

        private static List<Terrain> GatherSelectedTerrains()
        {
            var result = new List<Terrain>();
            GameObject[] selected = Selection.gameObjects;
            if (selected == null)
                return result;

            for (int i = 0; i < selected.Length; i++)
            {
                if (selected[i] == null) continue;
                Terrain t = selected[i].GetComponent<Terrain>();
                if (t != null && t.terrainData != null)
                    result.Add(t);
            }
            return result;
        }
    }
}
