// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unity.Notifications
{
    internal static class TextureAssetUtils
    {
        internal static readonly (string Folder, int SmallSize, int LargeSize)[] AndroidDensityBuckets =
        {
            ("drawable-mdpi", 24, 64),
            ("drawable-hdpi", 36, 96),
            ("drawable-xhdpi", 48, 128),
            ("drawable-xxhdpi", 72, 192),
            ("drawable-xxxhdpi", 96, 256),
        };

        internal static bool CanUseGpuBlit()
        {
            return SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null
                && Shader.Find("Hidden/BlitCopy") != null;
        }

        internal static bool TryReadSourcePixels(
            Texture2D source,
            out Color32[] pixels,
            out int width,
            out int height,
            bool allowGpuFallback = true)
        {
            pixels = null;
            width = 0;
            height = 0;

            if (source == null || source.width <= 0 || source.height <= 0)
                return false;

            // 1. Primary path: read directly on CPU (works identically in windowed and headless builds).
            if (source.isReadable)
            {
                Color32[] direct = source.GetPixels32();
                if (direct != null && direct.Length >= source.width * source.height)
                {
                    pixels = direct;
                    width = source.width;
                    height = source.height;
                    return true;
                }
            }

            // 2. Headless-safe asset fallback: decode original PNG/JPG bytes from disk without touching GPU/shaders.
            if (TryReadPixelsFromAssetFile(source, out pixels, out width, out height))
                return true;

            // 3. GPU fallback only when a real graphics device and blit shader are available.
            if (allowGpuFallback && CanUseGpuBlit())
            {
                if (TryReadPixelsViaGpuBlit(source, out pixels, out width, out height))
                    return true;
            }

            Debug.LogWarning(
                $"Unable to read pixels from non-readable notification icon texture '{source.name}' " +
                "in headless mode without a graphics blit shader. Enable Read/Write in Texture Import Settings " +
                "or use a PNG/JPG asset.");
            return false;
        }

        internal static byte[] EncodeNotificationIconPng(Texture2D source, int targetSize, bool monochromeWhiteAlpha)
        {
            return EncodeNotificationIconPng(source, targetSize, monochromeWhiteAlpha, allowGpuFallback: true);
        }

        internal static byte[] EncodeNotificationIconPng(
            Texture2D source,
            int targetSize,
            bool monochromeWhiteAlpha,
            bool allowGpuFallback)
        {
            if (source == null || targetSize <= 0)
                return null;

            if (!TryReadSourcePixels(source, out Color32[] srcPixels, out int srcWidth, out int srcHeight, allowGpuFallback))
                return null;

            return EncodeNotificationIconPng(srcPixels, srcWidth, srcHeight, targetSize, monochromeWhiteAlpha);
        }

        internal static byte[] EncodeNotificationIconPng(
            Color32[] sourcePixels,
            int sourceWidth,
            int sourceHeight,
            int targetSize,
            bool monochromeWhiteAlpha)
        {
            if (sourcePixels == null || sourceWidth <= 0 || sourceHeight <= 0 || targetSize <= 0)
                return null;
            if (sourcePixels.Length < sourceWidth * sourceHeight)
                return null;

            Color32[] resized = ResizePixels(sourcePixels, sourceWidth, sourceHeight, targetSize, monochromeWhiteAlpha);
            Texture2D output = null;
            try
            {
                output = new Texture2D(targetSize, targetSize, TextureFormat.RGBA32, false);
                output.SetPixels32(resized);
                output.Apply(false, false);
                return output.EncodeToPNG();
            }
            finally
            {
                if (output != null)
                    UnityEngine.Object.DestroyImmediate(output);
            }
        }

        internal static Color32[] ResizePixels(
            Color32[] sourcePixels,
            int sourceWidth,
            int sourceHeight,
            int targetSize,
            bool monochromeWhiteAlpha)
        {
            int dstCount = targetSize * targetSize;
            Color32[] dst = new Color32[dstCount];

            if (sourceWidth == targetSize && sourceHeight == targetSize)
            {
                if (monochromeWhiteAlpha)
                {
                    for (int i = 0; i < dstCount; i++)
                        dst[i] = new Color32(255, 255, 255, sourcePixels[i].a);
                }
                else
                {
                    Array.Copy(sourcePixels, dst, dstCount);
                }
                return dst;
            }

            if (sourceWidth >= targetSize && sourceHeight >= targetSize)
            {
                ResizeBoxDownscale(sourcePixels, sourceWidth, sourceHeight, dst, targetSize, monochromeWhiteAlpha);
                return dst;
            }

            ResizeBilinear(sourcePixels, sourceWidth, sourceHeight, dst, targetSize, monochromeWhiteAlpha);
            return dst;
        }

        private static void ResizeBoxDownscale(
            Color32[] src,
            int srcW,
            int srcH,
            Color32[] dst,
            int dstSize,
            bool monochromeWhiteAlpha)
        {
            float scaleX = (float)srcW / dstSize;
            float scaleY = (float)srcH / dstSize;

            for (int dy = 0; dy < dstSize; dy++)
            {
                float yStart = dy * scaleY;
                float yEnd = (dy + 1) * scaleY;
                int iy0 = (int)Math.Floor(yStart);
                int iy1 = Math.Min(srcH - 1, Math.Max(iy0, (int)Math.Ceiling(yEnd) - 1));
                int dstRow = dy * dstSize;

                for (int dx = 0; dx < dstSize; dx++)
                {
                    float xStart = dx * scaleX;
                    float xEnd = (dx + 1) * scaleX;
                    int ix0 = (int)Math.Floor(xStart);
                    int ix1 = Math.Min(srcW - 1, Math.Max(ix0, (int)Math.Ceiling(xEnd) - 1));

                    float totalW = 0f;
                    float sumA = 0f;
                    float sumR = 0f;
                    float sumG = 0f;
                    float sumB = 0f;

                    for (int iy = iy0; iy <= iy1; iy++)
                    {
                        float wy = Math.Min(iy + 1f, yEnd) - Math.Max(iy, yStart);
                        int srcRow = iy * srcW;

                        for (int ix = ix0; ix <= ix1; ix++)
                        {
                            float wx = Math.Min(ix + 1f, xEnd) - Math.Max(ix, xStart);
                            float w = wx * wy;
                            Color32 c = src[srcRow + ix];
                            totalW += w;
                            float wa = w * c.a;
                            sumA += wa;
                            if (!monochromeWhiteAlpha && c.a != 0)
                            {
                                sumR += wa * c.r;
                                sumG += wa * c.g;
                                sumB += wa * c.b;
                            }
                        }
                    }

                    byte a = totalW > 0f ? ClampByte(sumA / totalW) : (byte)0;
                    if (monochromeWhiteAlpha)
                    {
                        dst[dstRow + dx] = new Color32(255, 255, 255, a);
                    }
                    else if (sumA > 0f)
                    {
                        dst[dstRow + dx] = new Color32(
                            ClampByte(sumR / sumA),
                            ClampByte(sumG / sumA),
                            ClampByte(sumB / sumA),
                            a);
                    }
                    else
                    {
                        dst[dstRow + dx] = new Color32(0, 0, 0, 0);
                    }
                }
            }
        }

        private static void ResizeBilinear(
            Color32[] src,
            int srcW,
            int srcH,
            Color32[] dst,
            int dstSize,
            bool monochromeWhiteAlpha)
        {
            float scaleX = (float)srcW / dstSize;
            float scaleY = (float)srcH / dstSize;

            for (int dy = 0; dy < dstSize; dy++)
            {
                float v = (dy + 0.5f) * scaleY - 0.5f;
                int y0;
                int y1;
                float fy;
                if (v <= 0f)
                {
                    y0 = 0;
                    y1 = 0;
                    fy = 0f;
                }
                else if (v >= srcH - 1)
                {
                    y0 = srcH - 1;
                    y1 = srcH - 1;
                    fy = 0f;
                }
                else
                {
                    y0 = (int)v;
                    y1 = y0 + 1;
                    fy = v - y0;
                }

                float invFy = 1f - fy;
                int row0 = y0 * srcW;
                int row1 = y1 * srcW;
                int dstRow = dy * dstSize;

                for (int dx = 0; dx < dstSize; dx++)
                {
                    float u = (dx + 0.5f) * scaleX - 0.5f;
                    int x0;
                    int x1;
                    float fx;
                    if (u <= 0f)
                    {
                        x0 = 0;
                        x1 = 0;
                        fx = 0f;
                    }
                    else if (u >= srcW - 1)
                    {
                        x0 = srcW - 1;
                        x1 = srcW - 1;
                        fx = 0f;
                    }
                    else
                    {
                        x0 = (int)u;
                        x1 = x0 + 1;
                        fx = u - x0;
                    }

                    float invFx = 1f - fx;
                    float w00 = invFx * invFy;
                    float w10 = fx * invFy;
                    float w01 = invFx * fy;
                    float w11 = fx * fy;

                    Color32 c00 = src[row0 + x0];
                    Color32 c10 = src[row0 + x1];
                    Color32 c01 = src[row1 + x0];
                    Color32 c11 = src[row1 + x1];

                    float wa00 = w00 * c00.a;
                    float wa10 = w10 * c10.a;
                    float wa01 = w01 * c01.a;
                    float wa11 = w11 * c11.a;
                    float sumA = wa00 + wa10 + wa01 + wa11;
                    byte a = ClampByte(sumA);

                    if (monochromeWhiteAlpha)
                    {
                        dst[dstRow + dx] = new Color32(255, 255, 255, a);
                    }
                    else if (sumA > 0f)
                    {
                        float r = (wa00 * c00.r + wa10 * c10.r + wa01 * c01.r + wa11 * c11.r) / sumA;
                        float g = (wa00 * c00.g + wa10 * c10.g + wa01 * c01.g + wa11 * c11.g) / sumA;
                        float b = (wa00 * c00.b + wa10 * c10.b + wa01 * c01.b + wa11 * c11.b) / sumA;
                        dst[dstRow + dx] = new Color32(ClampByte(r), ClampByte(g), ClampByte(b), a);
                    }
                    else
                    {
                        dst[dstRow + dx] = new Color32(0, 0, 0, 0);
                    }
                }
            }
        }

        private static byte ClampByte(float value)
        {
            int rounded = (int)(value + 0.5f);
            if (rounded <= 0)
                return 0;
            if (rounded >= 255)
                return 255;
            return (byte)rounded;
        }

        private static bool TryReadPixelsFromAssetFile(
            Texture2D source,
            out Color32[] pixels,
            out int width,
            out int height)
        {
            pixels = null;
            width = 0;
            height = 0;

            string assetPath = AssetDatabase.GetAssetPath(source);
            if (string.IsNullOrEmpty(assetPath))
                return false;

            string fullPath = assetPath;
            if (!File.Exists(fullPath))
            {
                string projectRoot = Path.GetDirectoryName(Application.dataPath);
                if (!string.IsNullOrEmpty(projectRoot))
                    fullPath = Path.Combine(projectRoot, assetPath);
            }

            if (!File.Exists(fullPath))
                return false;

            byte[] fileBytes;
            try
            {
                fileBytes = File.ReadAllBytes(fullPath);
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }

            if (fileBytes == null || fileBytes.Length == 0)
                return false;

            Texture2D decoded = null;
            try
            {
                decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(decoded, fileBytes, markNonReadable: false))
                    return false;
                if (decoded.width <= 0 || decoded.height <= 0)
                    return false;

                Color32[] loaded = decoded.GetPixels32();
                if (loaded == null || loaded.Length < decoded.width * decoded.height)
                    return false;

                pixels = loaded;
                width = decoded.width;
                height = decoded.height;
                return true;
            }
            finally
            {
                if (decoded != null)
                    UnityEngine.Object.DestroyImmediate(decoded);
            }
        }

        private static bool TryReadPixelsViaGpuBlit(
            Texture2D source,
            out Color32[] pixels,
            out int width,
            out int height)
        {
            pixels = null;
            width = 0;
            height = 0;

            RenderTexture rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            Texture2D readable = null;
            try
            {
                Graphics.Blit(source, rt);
                RenderTexture.active = rt;
                readable = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
                readable.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
                readable.Apply(false, false);

                Color32[] readPixels = readable.GetPixels32();
                if (readPixels == null || readPixels.Length < source.width * source.height)
                    return false;

                pixels = readPixels;
                width = source.width;
                height = source.height;
                return true;
            }
            catch (ArgumentNullException)
            {
                return false;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                if (readable != null)
                    UnityEngine.Object.DestroyImmediate(readable);
            }
        }
    }
}
