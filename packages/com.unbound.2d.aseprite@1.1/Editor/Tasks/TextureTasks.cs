#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEditor.U2D.Aseprite.Common;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    internal static class TextureTasks
    {
        public struct PackedCell
        {
            public Layer layer;
            public Cell cell;
            public RectInt packedRect;
            public Vector2Int uvTransform;
        }

        public static void PackCellsToAtlas(
            List<Layer> layers,
            uint mosaicPadding,
            uint spritePadding,
            bool requireSquare,
            out NativeArray<Color32> atlasBuffer,
            out int atlasWidth,
            out int atlasHeight,
            out List<PackedCell> packedCells)
        {
            packedCells = new List<PackedCell>();
            var cellsToPack = new List<(Layer layer, Cell cell)>();

            if (layers != null)
            {
                for (int l = 0; l < layers.Count; l++)
                {
                    var layer = layers[l];
                    if (layer == null || layer.cells == null)
                        continue;
                    for (int c = 0; c < layer.cells.Count; c++)
                    {
                        var cell = layer.cells[c];
                        if (cell != null && cell.image.IsCreated && cell.cellRect.width > 0 && cell.cellRect.height > 0)
                            cellsToPack.Add((layer, cell));
                    }
                }
            }

            if (cellsToPack.Count == 0)
            {
                atlasWidth = 4;
                atlasHeight = 4;
                atlasBuffer = new NativeArray<Color32>(atlasWidth * atlasHeight, Allocator.Persistent, NativeArrayOptions.ClearMemory);
                return;
            }

            var srcRects = new RectInt[cellsToPack.Count];
            for (int i = 0; i < cellsToPack.Count; i++)
                srcRects[i] = cellsToPack[i].cell.cellRect;

            ImagePacker.Pack(
                srcRects,
                (int)mosaicPadding,
                spritePadding,
                requireSquare,
                out RectInt[] packedRects,
                out atlasWidth,
                out atlasHeight);

            atlasBuffer = new NativeArray<Color32>(atlasWidth * atlasHeight, Allocator.Persistent, NativeArrayOptions.ClearMemory);
            int halfSpritePad = (int)(spritePadding / 2u);

            try
            {
                for (int i = 0; i < cellsToPack.Count; i++)
                {
                    var (layer, cell) = cellsToPack[i];
                    RectInt destRect = packedRects[i];
                    var srcCrop = new RectInt(0, 0, cell.cellRect.width, cell.cellRect.height);

                    ImagePacker.BlitToAtlas(
                        cell.image,
                        cell.cellRect.width,
                        cell.cellRect.height,
                        srcCrop,
                        atlasBuffer,
                        atlasWidth,
                        atlasHeight,
                        destRect.x + halfSpritePad,
                        destRect.y + halfSpritePad);

                    packedCells.Add(new PackedCell
                    {
                        layer = layer,
                        cell = cell,
                        packedRect = destRect,
                        uvTransform = new Vector2Int(destRect.x, destRect.y)
                    });
                }
            }
            catch
            {
                if (atlasBuffer.IsCreated)
                    atlasBuffer.Dispose();
                throw;
            }
        }
    }
}
#endif
