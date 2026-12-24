#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    internal static class ImportMergedLayers
    {
        private struct FrameCellEntry : IComparable<FrameCellEntry>
        {
            public int layerIndex;
            public int additiveSortOrder;
            public Cell cell;

            public int CompareTo(FrameCellEntry other)
            {
                int effA = layerIndex + additiveSortOrder;
                int effB = other.layerIndex + other.additiveSortOrder;
                int cmp = effA.CompareTo(effB);
                if (cmp != 0) return cmp;
                cmp = additiveSortOrder.CompareTo(other.additiveSortOrder);
                if (cmp != 0) return cmp;
                return layerIndex.CompareTo(other.layerIndex);
            }
        }

        /// <summary>
        /// Composites all visible layers per frame into a single flattened layer named <paramref name="assetName"/>.
        /// Disposes the input layers' cell images after compositing.
        /// </summary>
        public static List<Layer> Merge(List<Layer> sourceLayers, int noOfFrames, string assetName)
        {
            var mergedLayer = new Layer
            {
                index = 0,
                uuid = ImportUtilities.ComputeLayerUuid(assetName),
                guid = 0,
                name = assetName,
                layerFlags = 0,
                layerType = LayerTypes.Normal,
                blendMode = BlendModes.Normal,
                parentIndex = -1,
                opacity = 1f
            };

            if (sourceLayers == null || sourceLayers.Count == 0 || noOfFrames <= 0)
                return new List<Layer> { mergedLayer };

            // Index each layer's cells by frameIndex for O(1) lookup including LinkedCells
            var layerCellMaps = new Dictionary<int, Cell>[sourceLayers.Count];
            var layerLinkMaps = new Dictionary<int, int>[sourceLayers.Count];

            for (int l = 0; l < sourceLayers.Count; l++)
            {
                var layer = sourceLayers[l];
                if (layer.layerType != LayerTypes.Normal)
                    continue;

                var cellMap = new Dictionary<int, Cell>(layer.cells.Count);
                for (int c = 0; c < layer.cells.Count; c++)
                    cellMap[layer.cells[c].frameIndex] = layer.cells[c];
                layerCellMaps[l] = cellMap;

                if (layer.linkedCells.Count > 0)
                {
                    var linkMap = new Dictionary<int, int>(layer.linkedCells.Count);
                    for (int k = 0; k < layer.linkedCells.Count; k++)
                        linkMap[layer.linkedCells[k].frameIndex] = layer.linkedCells[k].linkedToFrame;
                    layerLinkMaps[l] = linkMap;
                }
            }

            var frameEntries = new List<FrameCellEntry>(sourceLayers.Count);

            try
            {
                for (int f = 0; f < noOfFrames; f++)
                {
                    frameEntries.Clear();

                    for (int l = 0; l < sourceLayers.Count; l++)
                    {
                        var cellMap = layerCellMaps[l];
                        if (cellMap == null)
                            continue;

                        Cell resolved = null;
                        if (!cellMap.TryGetValue(f, out resolved))
                        {
                            var linkMap = layerLinkMaps[l];
                            if (linkMap != null && linkMap.TryGetValue(f, out int targetFrame))
                                cellMap.TryGetValue(targetFrame, out resolved);
                        }

                        if (resolved == null || !resolved.image.IsCreated || resolved.cellRect.width <= 0 || resolved.cellRect.height <= 0)
                            continue;

                        frameEntries.Add(new FrameCellEntry
                        {
                            layerIndex = sourceLayers[l].index,
                            additiveSortOrder = resolved.additiveSortOrder,
                            cell = resolved
                        });
                    }

                    if (frameEntries.Count == 0)
                        continue;

                    frameEntries.Sort();

                    // Compute union bounding box of all active cels in this frame
                    RectInt firstRect = frameEntries[0].cell.cellRect;
                    int minX = firstRect.xMin;
                    int minY = firstRect.yMin;
                    int maxX = firstRect.xMax;
                    int maxY = firstRect.yMax;

                    for (int i = 1; i < frameEntries.Count; i++)
                    {
                        RectInt r = frameEntries[i].cell.cellRect;
                        if (r.xMin < minX) minX = r.xMin;
                        if (r.yMin < minY) minY = r.yMin;
                        if (r.xMax > maxX) maxX = r.xMax;
                        if (r.yMax > maxY) maxY = r.yMax;
                    }

                    var combinedRect = new RectInt(minX, minY, maxX - minX, maxY - minY);
                    if (combinedRect.width <= 0 || combinedRect.height <= 0)
                        continue;

                    var composited = new NativeArray<Color32>(combinedRect.width * combinedRect.height, Allocator.Persistent, NativeArrayOptions.ClearMemory);
                    try
                    {
                        for (int i = 0; i < frameEntries.Count; i++)
                        {
                            var entry = frameEntries[i];
                            PixelBlends.Composite(
                                composited,
                                combinedRect.width,
                                combinedRect.height,
                                combinedRect,
                                entry.cell.image,
                                entry.cell.cellRect,
                                entry.cell.blendMode);
                        }

                        if (!CellTasks.TrimBottomLeftInPlace(ref composited, ref combinedRect))
                            continue;

                        string cellName = noOfFrames == 1 ? assetName : $"Frame_{f}";
                        mergedLayer.cells.Add(new Cell
                        {
                            name = cellName,
                            frameIndex = f,
                            additiveSortOrder = 0,
                            cellRect = combinedRect,
                            originalCellRect = combinedRect,
                            opacity = 1f,
                            blendMode = BlendModes.Normal,
                            image = composited,
                            ownsImage = true
                        });
                    }
                    catch
                    {
                        if (composited.IsCreated)
                            composited.Dispose();
                        throw;
                    }
                }
            }
            catch
            {
                mergedLayer.Dispose();
                throw;
            }

            // Dispose source layer cel buffers now that merged buffers own their own pixels
            for (int l = 0; l < sourceLayers.Count; l++)
                sourceLayers[l]?.Dispose();

            return new List<Layer> { mergedLayer };
        }
    }
}
#endif
