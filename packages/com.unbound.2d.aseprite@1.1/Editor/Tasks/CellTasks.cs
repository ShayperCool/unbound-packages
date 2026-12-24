#if UNITY_EDITOR
using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEditor.U2D.Aseprite.Common;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    internal static class CellTasks
    {
        /// <summary>
        /// Vertically flips a cel's raw top-left Aseprite pixel buffer into Unity bottom-left coordinates,
        /// scales alpha by <paramref name="combinedOpacity"/>, and trims it to its tight non-transparent rect.
        /// Returns false if the cel is empty or fully transparent.
        /// </summary>
        public static unsafe bool FlipScaleAndTrim(
            NativeArray<Color32> rawTopLeft,
            int rawWidth,
            int rawHeight,
            RectInt bottomLeftCellRect,
            float combinedOpacity,
            out NativeArray<Color32> trimmedBottomLeft,
            out RectInt trimmedCellRect)
        {
            trimmedBottomLeft = default;
            trimmedCellRect = default;

            if (!rawTopLeft.IsCreated || rawWidth <= 0 || rawHeight <= 0 || rawTopLeft.Length < rawWidth * rawHeight)
                return false;

            bool scaleAlpha = combinedOpacity < 0.9999f;
            float clampedOpacity = Mathf.Clamp01(combinedOpacity);

            int pixelCount = rawWidth * rawHeight;
            var flipped = new NativeArray<Color32>(pixelCount, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            try
            {
                Color32* srcPtr = (Color32*)rawTopLeft.GetUnsafeReadOnlyPtr();
                Color32* dstPtr = (Color32*)flipped.GetUnsafePtr();

                if (!scaleAlpha)
                {
                    long rowBytes = (long)rawWidth * sizeof(Color32);
                    for (int y = 0; y < rawHeight; y++)
                    {
                        int srcRow = rawHeight - 1 - y;
                        Buffer.MemoryCopy(
                            srcPtr + srcRow * rawWidth,
                            dstPtr + y * rawWidth,
                            rowBytes,
                            rowBytes);
                    }
                }
                else
                {
                    for (int y = 0; y < rawHeight; y++)
                    {
                        Color32* srcRow = srcPtr + (rawHeight - 1 - y) * rawWidth;
                        Color32* dstRow = dstPtr + y * rawWidth;
                        for (int x = 0; x < rawWidth; x++)
                        {
                            Color32 px = srcRow[x];
                            px.a = (byte)(px.a * clampedOpacity);
                            dstRow[x] = px;
                        }
                    }
                }

                RectInt tight = FindTightRectJob.Execute(flipped, rawWidth, rawHeight);
                if (tight.width <= 0 || tight.height <= 0)
                {
                    flipped.Dispose();
                    return false;
                }

                if (tight.x == 0 && tight.y == 0 && tight.width == rawWidth && tight.height == rawHeight)
                {
                    trimmedBottomLeft = flipped;
                    trimmedCellRect = bottomLeftCellRect;
                    return true;
                }

                var cropped = new NativeArray<Color32>(tight.width * tight.height, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                try
                {
                    Color32* cropPtr = (Color32*)cropped.GetUnsafePtr();
                    long cropRowBytes = (long)tight.width * sizeof(Color32);
                    for (int y = 0; y < tight.height; y++)
                    {
                        Buffer.MemoryCopy(
                            dstPtr + (tight.y + y) * rawWidth + tight.x,
                            cropPtr + y * tight.width,
                            cropRowBytes,
                            cropRowBytes);
                    }
                }
                catch
                {
                    cropped.Dispose();
                    throw;
                }
                finally
                {
                    flipped.Dispose();
                }

                trimmedBottomLeft = cropped;
                trimmedCellRect = new RectInt(
                    bottomLeftCellRect.x + tight.x,
                    bottomLeftCellRect.y + tight.y,
                    tight.width,
                    tight.height);
                return true;
            }
            catch
            {
                if (flipped.IsCreated)
                    flipped.Dispose();
                throw;
            }
        }

        /// <summary>
        /// Trims an already bottom-left-oriented pixel buffer to its tight non-transparent bounding box.
        /// Disposes the source buffer if replaced by a smaller cropped buffer or if fully transparent.
        /// </summary>
        public static unsafe bool TrimBottomLeftInPlace(
            ref NativeArray<Color32> buffer,
            ref RectInt cellRect)
        {
            if (!buffer.IsCreated || cellRect.width <= 0 || cellRect.height <= 0)
                return false;

            RectInt tight = FindTightRectJob.Execute(buffer, cellRect.width, cellRect.height);
            if (tight.width <= 0 || tight.height <= 0)
            {
                buffer.Dispose();
                buffer = default;
                cellRect = default;
                return false;
            }

            if (tight.x == 0 && tight.y == 0 && tight.width == cellRect.width && tight.height == cellRect.height)
                return true;

            var cropped = new NativeArray<Color32>(tight.width * tight.height, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            try
            {
                Color32* srcPtr = (Color32*)buffer.GetUnsafeReadOnlyPtr();
                Color32* dstPtr = (Color32*)cropped.GetUnsafePtr();
                long rowBytes = (long)tight.width * sizeof(Color32);
                int srcW = cellRect.width;
                for (int y = 0; y < tight.height; y++)
                {
                    Buffer.MemoryCopy(
                        srcPtr + (tight.y + y) * srcW + tight.x,
                        dstPtr + y * tight.width,
                        rowBytes,
                        rowBytes);
                }
            }
            catch
            {
                cropped.Dispose();
                throw;
            }

            buffer.Dispose();
            buffer = cropped;
            cellRect = new RectInt(
                cellRect.x + tight.x,
                cellRect.y + tight.y,
                tight.width,
                tight.height);
            return true;
        }
    }
}
#endif
