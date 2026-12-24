using System;
using NUnit.Framework;

namespace UnityEngine.Rendering.Tests
{
    internal static class ReadbackChecks
    {
        // Compare every pixel, including partial blocks at the image boundaries.
        internal static void CheckImage(Color[] data, int width, int height, Func<int, int, Color> expected,
            string label, float meanLimit, float patchLimit, float tileLimit)
        {
            Assert.AreEqual(width * height, data.Length);
            float total = 0, worst8 = 0, worst32 = 0;
            for (int by = 0; by < height; by += 32)
            for (int bx = 0; bx < width; bx += 32)
            {
                float tile = 0;
                int bottom = Mathf.Min(height, by + 32), right = Mathf.Min(width, bx + 32);
                for (int y = by; y < bottom; y += 8)
                for (int x = bx; x < right; x += 8)
                {
                    float patch = 0;
                    int endY = Mathf.Min(bottom, y + 8), endX = Mathf.Min(right, x + 8);
                    for (int j = y; j < endY; j++)
                    for (int i = x; i < endX; i++)
                    {
                        Color d = data[j * width + i] - expected(i, j);
                        float error = (Mathf.Abs(d.r) + Mathf.Abs(d.g) + Mathf.Abs(d.b)) / 3;
                        if (float.IsNaN(error) || float.IsInfinity(error))
                            throw new AssertionException($"{label} nonfinite RGB error at ({i}, {j})");
                        patch += error;
                    }
                    worst8 = Mathf.Max(worst8, patch / ((endY - y) * (endX - x)));
                    tile += patch;
                }
                worst32 = Mathf.Max(worst32, tile / ((right - bx) * (bottom - by)));
                total += tile;
            }
            float mean = total / (width * height);
            Debug.Log($"{label} mean {mean:G6} tile8 {worst8:G6} tile32 {worst32:G6}");
            Assert.Less(mean, meanLimit);
            Assert.Less(worst8, patchLimit);
            Assert.Less(worst32, tileLimit);
        }

        // Two 32x32 tiles, each made up of constant 8-pixel-wide strips.
        internal static void CheckTiles(Color[] pixels, Func<int, Color> expected, string label, float tolerance = 1e-5f)
        {
            string description = $"{label} {pixels[0]} lighting {pixels[24]}";
            CheckImage(pixels, 64, 32, (x, y) => expected(x & ~7), description, tolerance, tolerance, tolerance);
        }
    }
}
