#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if ENABLE_URP
using UnityEngine.Rendering.Universal;
#endif

namespace UnityEditor.U2D.Aseprite
{
    internal static class PrefabGeneration
    {
        public static GameObject Generate(
            List<Layer> layers,
            Dictionary<string, Sprite> spritesById,
            Vector2Int canvasSize,
            AsepriteImporterSettings settings,
            float pixelsPerUnit,
            out Dictionary<Layer, string> layerTransformPaths)
        {
            layerTransformPaths = new Dictionary<Layer, string>();
            if (layers == null || layers.Count == 0 || spritesById == null || spritesById.Count == 0)
                return null;

            var root = new GameObject("Root");

            if (layers.Count == 1)
            {
                Layer singleLayer = layers[0];
                layerTransformPaths[singleLayer] = string.Empty;
                if (singleLayer.layerType == LayerTypes.Normal && singleLayer.cells.Count > 0)
                {
                    Cell firstCell = FindFirstFrameCell(singleLayer);
                    var sr = root.AddComponent<SpriteRenderer>();
                    if (firstCell != null && !string.IsNullOrEmpty(firstCell.spriteId) &&
                        spritesById.TryGetValue(firstCell.spriteId, out Sprite sp))
                    {
                        sr.sprite = sp;
                    }
                    sr.sortingOrder = singleLayer.index + (firstCell != null ? firstCell.additiveSortOrder : 0);

#if ENABLE_URP
                    if (settings.addShadowCasters)
                        root.AddComponent<ShadowCaster2D>();
#endif
                }
                return root;
            }

            if (settings.addSortingGroup)
                root.AddComponent<SortingGroup>();

#if ENABLE_URP
            if (settings.addShadowCasters)
                root.AddComponent<CompositeShadowCaster2D>();
#endif

            var layerObjects = new GameObject[layers.Count];
            var paths = new string[layers.Count];
            float ppu = pixelsPerUnit > 0f ? pixelsPerUnit : 100f;
            Vector2 canvasAnchorNorm = ImportUtilities.GetPivotValue(settings.defaultPivotAlignment, settings.customPivotPosition);
            Vector2 canvasAnchorPx = new Vector2(canvasAnchorNorm.x * canvasSize.x, canvasAnchorNorm.y * canvasSize.y);

            for (int i = 0; i < layers.Count; i++)
            {
                Layer layer = layers[i];
                var go = new GameObject(string.IsNullOrEmpty(layer.name) ? $"Layer_{i}" : layer.name);
                layerObjects[i] = go;

                int parentIdx = layer.parentIndex;
                if (parentIdx >= 0 && parentIdx < i && layerObjects[parentIdx] != null)
                {
                    go.transform.SetParent(layerObjects[parentIdx].transform, false);
                    paths[i] = string.IsNullOrEmpty(paths[parentIdx])
                        ? go.name
                        : $"{paths[parentIdx]}/{go.name}";
                }
                else
                {
                    go.transform.SetParent(root.transform, false);
                    paths[i] = go.name;
                }

                layerTransformPaths[layer] = paths[i];

                if (layer.layerType == LayerTypes.Normal && layer.cells.Count > 0)
                {
                    Cell firstCell = FindFirstFrameCell(layer);
                    var sr = go.AddComponent<SpriteRenderer>();
                    Sprite sp = null;
                    if (firstCell != null && !string.IsNullOrEmpty(firstCell.spriteId))
                        spritesById.TryGetValue(firstCell.spriteId, out sp);

                    sr.sprite = sp;
                    sr.sortingOrder = layer.index + (firstCell != null ? firstCell.additiveSortOrder : 0);

                    if (settings.defaultPivotSpace == PivotSpaces.Canvas || firstCell == null)
                    {
                        go.transform.localPosition = Vector3.zero;
                    }
                    else
                    {
                        Vector2 localPivotNorm = ImportUtilities.GetPivotValue(settings.defaultPivotAlignment, settings.customPivotPosition);
                        float halfPad = (int)(settings.spritePadding / 2u);
                        float paddedW = firstCell.cellRect.width + settings.spritePadding;
                        float paddedH = firstCell.cellRect.height + settings.spritePadding;
                        float cellPivotCanvasX = (firstCell.cellRect.x - halfPad) + localPivotNorm.x * paddedW;
                        float cellPivotCanvasY = (firstCell.cellRect.y - halfPad) + localPivotNorm.y * paddedH;
                        go.transform.localPosition = new Vector3(
                            (cellPivotCanvasX - canvasAnchorPx.x) / ppu,
                            (cellPivotCanvasY - canvasAnchorPx.y) / ppu,
                            0f);
                    }

#if ENABLE_URP
                    if (settings.addShadowCasters)
                        go.AddComponent<ShadowCaster2D>();
#endif
                }
                else
                {
                    go.transform.localPosition = Vector3.zero;
                }
            }

            return root;
        }

        private static Cell FindFirstFrameCell(Layer layer)
        {
            if (layer.cells == null || layer.cells.Count == 0)
                return null;
            Cell best = layer.cells[0];
            for (int i = 1; i < layer.cells.Count; i++)
            {
                if (layer.cells[i].frameIndex < best.frameIndex)
                    best = layer.cells[i];
            }
            return best;
        }
    }
}
#endif
