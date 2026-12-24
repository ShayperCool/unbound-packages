#if UNITY_EDITOR
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite.Common
{
    internal static class FindTightRectJob
    {
        /// <summary>
        /// Computes the tight non-transparent bounding box (alpha &gt; 0) of a bottom-up pixel buffer.
        /// Returns an empty RectInt (width == 0 || height == 0) when all pixels are fully transparent.
        /// </summary>
        public static unsafe RectInt Execute(NativeArray<Color32> pixels, int width, int height)
        {
            if (!pixels.IsCreated || width <= 0 || height <= 0 || pixels.Length < width * height)
                return new RectInt(0, 0, 0, 0);

            Color32* ptr = (Color32*)pixels.GetUnsafeReadOnlyPtr();

            int minY = -1;
            for (int y = 0; y < height; y++)
            {
                Color32* row = ptr + y * width;
                for (int x = 0; x < width; x++)
                {
                    if (row[x].a != 0)
                    {
                        minY = y;
                        break;
                    }
                }
                if (minY != -1)
                    break;
            }

            if (minY == -1)
                return new RectInt(0, 0, 0, 0);

            int maxY = minY;
            for (int y = height - 1; y > minY; y--)
            {
                Color32* row = ptr + y * width;
                bool found = false;
                for (int x = 0; x < width; x++)
                {
                    if (row[x].a != 0)
                    {
                        maxY = y;
                        found = true;
                        break;
                    }
                }
                if (found)
                    break;
            }

            int minX = width;
            int maxX = -1;
            for (int y = minY; y <= maxY; y++)
            {
                Color32* row = ptr + y * width;
                for (int x = 0; x < minX; x++)
                {
                    if (row[x].a != 0)
                    {
                        minX = x;
                        break;
                    }
                }
                for (int x = width - 1; x > maxX; x--)
                {
                    if (row[x].a != 0)
                    {
                        maxX = x;
                        break;
                    }
                }
            }

            if (minX > maxX)
                return new RectInt(0, 0, 0, 0);

            return new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }
    }
}
#endif
