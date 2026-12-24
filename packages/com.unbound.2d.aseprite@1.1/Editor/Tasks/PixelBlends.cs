#if UNITY_EDITOR
using System;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    internal static class PixelBlends
    {
        private const float Inv255 = 1f / 255f;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static byte FloatToByte(float v)
        {
            if (v <= 0f) return 0;
            if (v >= 1f) return 255;
            return (byte)(v * 255f + 0.5f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float Clamp01(float v)
        {
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float Lum(float r, float g, float b) => 0.3f * r + 0.59f * g + 0.11f * b;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float Sat(float r, float g, float b)
        {
            float max = r > g ? (r > b ? r : b) : (g > b ? g : b);
            float min = r < g ? (r < b ? r : b) : (g < b ? g : b);
            return max - min;
        }

        private static void ClipColor(ref float r, ref float g, ref float b)
        {
            float l = Lum(r, g, b);
            float n = r < g ? (r < b ? r : b) : (g < b ? g : b);
            float x = r > g ? (r > b ? r : b) : (g > b ? g : b);

            if (n < 0f)
            {
                float denom = l - n;
                if (denom > 1e-6f)
                {
                    r = l + ((r - l) * l) / denom;
                    g = l + ((g - l) * l) / denom;
                    b = l + ((b - l) * l) / denom;
                }
            }
            if (x > 1f)
            {
                float denom = x - l;
                if (denom > 1e-6f)
                {
                    r = l + ((r - l) * (1f - l)) / denom;
                    g = l + ((g - l) * (1f - l)) / denom;
                    b = l + ((b - l) * (1f - l)) / denom;
                }
            }
        }

        private static void SetLum(ref float r, ref float g, ref float b, float l)
        {
            float d = l - Lum(r, g, b);
            r += d;
            g += d;
            b += d;
            ClipColor(ref r, ref g, ref b);
        }

        private static void SetSat(ref float r, ref float g, ref float b, float s)
        {
            // Order channels min <= mid <= max without heap allocation
            if (r <= g && r <= b)
            {
                if (g <= b) SetSatOrdered(ref r, ref g, ref b, s);
                else SetSatOrdered(ref r, ref b, ref g, s);
            }
            else if (g <= r && g <= b)
            {
                if (r <= b) SetSatOrdered(ref g, ref r, ref b, s);
                else SetSatOrdered(ref g, ref b, ref r, s);
            }
            else
            {
                if (r <= g) SetSatOrdered(ref b, ref r, ref g, s);
                else SetSatOrdered(ref b, ref g, ref r, s);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void SetSatOrdered(ref float cMin, ref float cMid, ref float cMax, float s)
        {
            if (cMax > cMin)
            {
                cMid = ((cMid - cMin) * s) / (cMax - cMin);
                cMax = s;
            }
            else
            {
                cMid = 0f;
                cMax = 0f;
            }
            cMin = 0f;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float BlendChannel(BlendModes mode, float b, float s)
        {
            switch (mode)
            {
                case BlendModes.Normal:
                    return s;
                case BlendModes.Multiply:
                    return b * s;
                case BlendModes.Screen:
                    return b + s - b * s;
                case BlendModes.Overlay:
                    return b <= 0.5f ? 2f * b * s : 1f - 2f * (1f - b) * (1f - s);
                case BlendModes.Darken:
                    return b < s ? b : s;
                case BlendModes.Lighten:
                    return b > s ? b : s;
                case BlendModes.ColorDodge:
                    if (b <= 0f) return 0f;
                    if (s >= 1f) return 1f;
                    return Clamp01(b / (1f - s));
                case BlendModes.ColorBurn:
                    if (b >= 1f) return 1f;
                    if (s <= 0f) return 0f;
                    return 1f - Clamp01((1f - b) / s);
                case BlendModes.HardLight:
                    return s <= 0.5f ? 2f * b * s : 1f - 2f * (1f - b) * (1f - s);
                case BlendModes.SoftLight:
                    if (s <= 0.5f)
                        return b - (1f - 2f * s) * b * (1f - b);
                    float d = b <= 0.25f ? ((16f * b - 12f) * b + 4f) * b : Mathf.Sqrt(b);
                    return b + (2f * s - 1f) * (d - b);
                case BlendModes.Difference:
                    return b > s ? b - s : s - b;
                case BlendModes.Exclusion:
                    return b + s - 2f * b * s;
                case BlendModes.Addition:
                    return Clamp01(b + s);
                case BlendModes.Subtract:
                    return Clamp01(b - s);
                case BlendModes.Divide:
                    if (s <= 0f) return b <= 0f ? 0f : 1f;
                    return Clamp01(b / s);
                default:
                    return s;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Color32 BlendPixel(Color32 dst, Color32 src, BlendModes mode)
        {
            if (src.a == 0)
                return dst;
            if (dst.a == 0)
                return src;

            // Fast integer path for opaque Normal blend
            if (mode == BlendModes.Normal && src.a == 255)
                return src;

            float dr = dst.r * Inv255;
            float dg = dst.g * Inv255;
            float db = dst.b * Inv255;
            float da = dst.a * Inv255;

            float sr = src.r * Inv255;
            float sg = src.g * Inv255;
            float sb = src.b * Inv255;
            float sa = src.a * Inv255;

            float br, bg, bb;
            switch (mode)
            {
                case BlendModes.Hue:
                    br = sr; bg = sg; bb = sb;
                    SetSat(ref br, ref bg, ref bb, Sat(dr, dg, db));
                    SetLum(ref br, ref bg, ref bb, Lum(dr, dg, db));
                    break;
                case BlendModes.Saturation:
                    br = dr; bg = dg; bb = db;
                    SetSat(ref br, ref bg, ref bb, Sat(sr, sg, sb));
                    SetLum(ref br, ref bg, ref bb, Lum(dr, dg, db));
                    break;
                case BlendModes.Color:
                    br = sr; bg = sg; bb = sb;
                    SetLum(ref br, ref bg, ref bb, Lum(dr, dg, db));
                    break;
                case BlendModes.Luminosity:
                    br = dr; bg = dg; bb = db;
                    SetLum(ref br, ref bg, ref bb, Lum(sr, sg, sb));
                    break;
                default:
                    br = BlendChannel(mode, dr, sr);
                    bg = BlendChannel(mode, dg, sg);
                    bb = BlendChannel(mode, db, sb);
                    break;
            }

            float outA = sa + da * (1f - sa);
            if (outA <= 0f)
                return new Color32(0, 0, 0, 0);

            float invOutA = 1f / outA;
            float dstTerm = (1f - sa) * da;
            float srcTerm = sa * (1f - da);
            float blendTerm = sa * da;

            float outR = (dstTerm * dr + srcTerm * sr + blendTerm * br) * invOutA;
            float outG = (dstTerm * dg + srcTerm * sg + blendTerm * bg) * invOutA;
            float outB = (dstTerm * db + srcTerm * sb + blendTerm * bb) * invOutA;

            return new Color32(
                FloatToByte(outR),
                FloatToByte(outG),
                FloatToByte(outB),
                FloatToByte(outA));
        }

        public static unsafe void Composite(
            NativeArray<Color32> dst,
            int dstWidth,
            int dstHeight,
            RectInt dstCanvasRect,
            NativeArray<Color32> src,
            RectInt srcCanvasRect,
            BlendModes blendMode)
        {
            if (!dst.IsCreated || !src.IsCreated || srcCanvasRect.width <= 0 || srcCanvasRect.height <= 0)
                return;

            Color32* dstPtr = (Color32*)dst.GetUnsafePtr();
            Color32* srcPtr = (Color32*)src.GetUnsafeReadOnlyPtr();

            int offsetX = srcCanvasRect.x - dstCanvasRect.x;
            int offsetY = srcCanvasRect.y - dstCanvasRect.y;

            int srcW = srcCanvasRect.width;
            int srcH = srcCanvasRect.height;

            int startY = Math.Max(0, -offsetY);
            int endY = Math.Min(srcH, dstHeight - offsetY);
            int startX = Math.Max(0, -offsetX);
            int endX = Math.Min(srcW, dstWidth - offsetX);

            for (int sy = startY; sy < endY; sy++)
            {
                Color32* srcRow = srcPtr + sy * srcW;
                Color32* dstRow = dstPtr + (sy + offsetY) * dstWidth + offsetX;
                for (int sx = startX; sx < endX; sx++)
                {
                    Color32 s = srcRow[sx];
                    if (s.a == 0)
                        continue;
                    dstRow[sx] = BlendPixel(dstRow[sx], s, blendMode);
                }
            }
        }
    }
}
#endif
