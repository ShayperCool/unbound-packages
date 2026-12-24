#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    internal static class ImportUtilities
    {
        public static UUID ComputeLayerUuid(string key)
        {
            unchecked
            {
                uint hash = 2166136261u;
                if (!string.IsNullOrEmpty(key))
                {
                    for (int i = 0; i < key.Length; i++)
                        hash = (hash ^ key[i]) * 16777619u;
                }
                return new UUID(hash, 0u, 0u, 0u);
            }
        }

        public static Vector2 GetPivotValue(SpriteAlignment alignment, Vector2 customPivot)
        {
            switch (alignment)
            {
                case SpriteAlignment.Center: return new Vector2(0.5f, 0.5f);
                case SpriteAlignment.TopLeft: return new Vector2(0f, 1f);
                case SpriteAlignment.TopCenter: return new Vector2(0.5f, 1f);
                case SpriteAlignment.TopRight: return new Vector2(1f, 1f);
                case SpriteAlignment.LeftCenter: return new Vector2(0f, 0.5f);
                case SpriteAlignment.RightCenter: return new Vector2(1f, 0.5f);
                case SpriteAlignment.BottomLeft: return new Vector2(0f, 0f);
                case SpriteAlignment.BottomCenter: return new Vector2(0.5f, 0f);
                case SpriteAlignment.BottomRight: return new Vector2(1f, 0f);
                case SpriteAlignment.Custom: return customPivot;
                default: return new Vector2(0.5f, 0.5f);
            }
        }

        public static Vector2 CalculateCellPivot(
            RectInt cellRect,
            Vector2Int canvasSize,
            PivotSpaces pivotSpace,
            SpriteAlignment alignment,
            Vector2 customPivot,
            uint spritePadding,
            out SpriteAlignment resolvedAlignment)
        {
            if (pivotSpace == PivotSpaces.Local)
            {
                resolvedAlignment = alignment;
                return alignment == SpriteAlignment.Custom ? customPivot : GetPivotValue(alignment, customPivot);
            }

            resolvedAlignment = SpriteAlignment.Custom;
            Vector2 canvasNorm = GetPivotValue(alignment, customPivot);
            float anchorX = canvasNorm.x * canvasSize.x;
            float anchorY = canvasNorm.y * canvasSize.y;

            float halfPad = (int)(spritePadding / 2u);
            float paddedW = Math.Max(1f, cellRect.width + spritePadding);
            float paddedH = Math.Max(1f, cellRect.height + spritePadding);

            float pivotX = ((anchorX - cellRect.x) + halfPad) / paddedW;
            float pivotY = ((anchorY - cellRect.y) + halfPad) / paddedH;
            return new Vector2(pivotX, pivotY);
        }

        public static void ExtractLayersFramesAndTags(
            AsepriteFile file,
            bool includeHiddenLayers,
            out List<Layer> visibleLayers,
            out FrameInfo[] frames,
            out List<TagInfo> tags)
        {
            visibleLayers = new List<Layer>();
            tags = new List<TagInfo>();

            int frameCount = file != null ? file.frameData.Count : 0;
            frames = new FrameInfo[frameCount];
            if (file == null || frameCount == 0)
                return;

            var allLayerChunks = new List<LayerChunk>();
            var rawTagList = new List<TagData>();

            // Collect layers, tags, and per-frame metadata/events
            for (int f = 0; f < frameCount; f++)
            {
                FrameData fd = file.frameData[f];
                int dur = fd.frameDuration > 0 ? fd.frameDuration : (file.animSpeed > 0 ? file.animSpeed : 100);
                frames[f] = new FrameInfo { durationMs = dur, eventNames = null };

                var chunks = fd.internalChunks;
                for (int c = 0; c < chunks.Count; c++)
                {
                    BaseChunk chunk = chunks[c];
                    if (chunk is LayerChunk lc)
                    {
                        allLayerChunks.Add(lc);
                    }
                    else if (chunk is TagsChunk tc)
                    {
                        var td = tc.tagData;
                        for (int t = 0; t < td.Count; t++)
                            rawTagList.Add(td[t]);
                    }
                    else if (chunk is CellChunk cellChunk && cellChunk.dataChunk != null)
                    {
                        ExtractEventsFromUserData(cellChunk.dataChunk.text, ref frames[f].eventNames);
                    }
                }
            }

            // Build full layer list with parent indices and effective visibility
            int totalLayers = allLayerChunks.Count;
            var allLayers = new Layer[totalLayers];
            var parentIndices = new int[totalLayers];
            var effectivelyVisible = new bool[totalLayers];
            var levelStack = new List<int>(8);
            var fullPaths = new string[totalLayers];

            // Track sibling names per parent for deterministic disambiguation
            var siblingNameCounts = new Dictionary<(int parent, string name), int>();

            for (int i = 0; i < totalLayers; i++)
            {
                LayerChunk lc = allLayerChunks[i];
                int level = lc.childLevel;

                while (levelStack.Count > level)
                    levelStack.RemoveAt(levelStack.Count - 1);

                int parentIdx = level > 0 && levelStack.Count > 0 ? levelStack[levelStack.Count - 1] : -1;
                parentIndices[i] = parentIdx;

                while (levelStack.Count <= level)
                    levelStack.Add(i);
                levelStack[level] = i;

                bool selfVisible = (lc.flags & LayerFlags.Visible) != 0;
                bool ancVisible = parentIdx < 0 || effectivelyVisible[parentIdx];
                effectivelyVisible[i] = selfVisible && ancVisible;

                string baseName = string.IsNullOrEmpty(lc.name) ? $"Layer_{i}" : lc.name;
                var key = (parentIdx, baseName);
                if (siblingNameCounts.TryGetValue(key, out int seenCount))
                {
                    siblingNameCounts[key] = seenCount + 1;
                    baseName = $"{baseName}_{seenCount}";
                }
                else
                {
                    siblingNameCounts[key] = 1;
                }

                fullPaths[i] = parentIdx >= 0 ? $"{fullPaths[parentIdx]}/{baseName}" : baseName;

                UUID layerUuid = lc.hasUuid ? lc.uuid : ComputeLayerUuid(fullPaths[i]);
                float layerOpacity = (file.headerFlags & AsepriteFile.HeaderFlagLayerOpacityValid) != 0
                    ? (lc.opacity / 255f)
                    : (lc.opacity > 0 ? lc.opacity / 255f : 1f);

                allLayers[i] = new Layer
                {
                    index = i,
                    uuid = layerUuid,
                    guid = 0,
                    name = baseName,
                    layerFlags = lc.flags,
                    layerType = lc.layerType,
                    blendMode = lc.blendMode,
                    parentIndex = parentIdx,
                    opacity = layerOpacity
                };
            }

            // Populate cells & linked cells per layer from all frames
            try
            {
                int canvasHeight = file.height;
                for (int f = 0; f < frameCount; f++)
                {
                    var chunks = file.frameData[f].internalChunks;
                    for (int c = 0; c < chunks.Count; c++)
                    {
                        if (!(chunks[c] is CellChunk cc))
                            continue;

                        int layerIdx = cc.layerIndex;
                        if (layerIdx < 0 || layerIdx >= totalLayers)
                            continue;

                        Layer layer = allLayers[layerIdx];
                        if (layer.layerType != LayerTypes.Normal)
                            continue;

                        if (!includeHiddenLayers && !effectivelyVisible[layerIdx])
                            continue;

                        if (cc.cellType == CellTypes.LinkedCell)
                        {
                            layer.linkedCells.Add(new LinkedCell
                            {
                                frameIndex = f,
                                linkedToFrame = cc.linkedToFrame
                            });
                        }
                        else if (cc.cellType == CellTypes.RawImage || cc.cellType == CellTypes.CompressedImage)
                        {
                            if (cc.width == 0 || cc.height == 0 || !cc.image.IsCreated)
                                continue;

                            float combinedOpacity = (cc.opacity / 255f) * layer.opacity;
                            var bottomLeftRect = new RectInt(
                                cc.posX,
                                canvasHeight - cc.posY - cc.height,
                                cc.width,
                                cc.height);

                            if (CellTasks.FlipScaleAndTrim(
                                    cc.image,
                                    cc.width,
                                    cc.height,
                                    bottomLeftRect,
                                    combinedOpacity,
                                    out NativeArray<Color32> trimmedImg,
                                    out RectInt trimmedRect))
                            {
                                layer.cells.Add(new Cell
                                {
                                    name = layer.name,
                                    frameIndex = f,
                                    additiveSortOrder = cc.zIndex,
                                    cellRect = trimmedRect,
                                    originalCellRect = trimmedRect,
                                    opacity = combinedOpacity,
                                    blendMode = layer.blendMode,
                                    image = trimmedImg,
                                    ownsImage = true
                                });
                            }
                        }
                    }
                }

                // Filter visible layers (and remap parentIndex to filtered list indices while keeping original layer.index for sortingOrder)
                var oldToNewParent = new int[totalLayers];
                for (int i = 0; i < totalLayers; i++)
                    oldToNewParent[i] = -1;

                for (int i = 0; i < totalLayers; i++)
                {
                    Layer layer = allLayers[i];
                    if (layer.layerType == LayerTypes.Tilemap)
                    {
                        layer.Dispose();
                        continue;
                    }
                    if (!includeHiddenLayers && !effectivelyVisible[i])
                    {
                        layer.Dispose();
                        continue;
                    }

                    // Name cells on this layer per specification: 1 cell -> <layerName>, >1 -> <layerName>_Frame_<frameIndex>
                    if (layer.cells.Count == 1)
                    {
                        layer.cells[0].name = layer.name;
                    }
                    else
                    {
                        for (int ci = 0; ci < layer.cells.Count; ci++)
                            layer.cells[ci].name = $"{layer.name}_Frame_{layer.cells[ci].frameIndex}";
                    }

                    oldToNewParent[i] = visibleLayers.Count;
                    layer.parentIndex = layer.parentIndex >= 0 ? oldToNewParent[layer.parentIndex] : -1;
                    visibleLayers.Add(layer);
                }
            }
            catch
            {
                for (int i = 0; i < totalLayers; i++)
                    allLayers[i]?.Dispose();
                visibleLayers.Clear();
                throw;
            }

            // Disambiguate tags
            var usedTagNames = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < rawTagList.Count; i++)
            {
                TagData td = rawTagList[i];
                int from = Math.Max(0, Math.Min(td.fromFrame, frameCount - 1));
                int toExcl = Math.Max(from + 1, Math.Min(td.toFrame + 1, frameCount));

                string tagName = string.IsNullOrEmpty(td.name) ? $"Tag_{i}" : td.name;
                if (!usedTagNames.Add(tagName))
                {
                    int suffix = 0;
                    string candidate;
                    do
                    {
                        candidate = $"{tagName}_{suffix++}";
                    }
                    while (!usedTagNames.Add(candidate));
                    Debug.LogWarning($"Duplicate Aseprite tag name '{tagName}' renamed to '{candidate}'.");
                    tagName = candidate;
                }

                tags.Add(new TagInfo
                {
                    name = tagName,
                    fromFrame = from,
                    toFrameExclusive = toExcl,
                    noOfRepeats = td.noOfRepeats
                });
            }
        }

        private static void ExtractEventsFromUserData(string text, ref List<string> eventNames)
        {
            if (string.IsNullOrEmpty(text))
                return;

            const string prefix = "event:";
            int idx = 0;
            while (idx < text.Length)
            {
                int sep = text.IndexOf(';', idx);
                int end = sep >= 0 ? sep : text.Length;
                int len = end - idx;

                if (len > prefix.Length)
                {
                    // Trim leading whitespace before checking "event:"
                    int start = idx;
                    while (start < end && char.IsWhiteSpace(text[start]))
                        start++;

                    if (end - start > prefix.Length &&
                        string.Compare(text, start, prefix, 0, prefix.Length, StringComparison.Ordinal) == 0)
                    {
                        string evName = text.Substring(start + prefix.Length, end - (start + prefix.Length)).Trim();
                        if (!string.IsNullOrEmpty(evName))
                        {
                            if (eventNames == null)
                                eventNames = new List<string>(2);
                            eventNames.Add(evName);
                        }
                    }
                }

                if (sep < 0)
                    break;
                idx = sep + 1;
            }
        }
    }
}
#endif
