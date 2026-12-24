#if UNITY_EDITOR
using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite.Common
{
    internal static class ImagePacker
    {
        private struct PackItem : IComparable<PackItem>
        {
            public int index;
            public int paddedWidth;
            public int paddedHeight;
            public int maxSide;
            public long area;

            public int CompareTo(PackItem other)
            {
                int cmp = other.maxSide.CompareTo(maxSide);
                if (cmp != 0) return cmp;
                cmp = other.area.CompareTo(area);
                if (cmp != 0) return cmp;
                return index.CompareTo(other.index);
            }
        }

        public static int NextPowerOfTwo(int value)
        {
            if (value <= 1) return 1;
            int v = value - 1;
            v |= v >> 1;
            v |= v >> 2;
            v |= v >> 4;
            v |= v >> 8;
            v |= v >> 16;
            return v + 1;
        }

        public static void Pack(
            RectInt[] sourceRects,
            int mosaicPadding,
            uint spritePadding,
            bool requireSquare,
            out RectInt[] packedRects,
            out int atlasWidth,
            out int atlasHeight)
        {
            int count = sourceRects != null ? sourceRects.Length : 0;
            packedRects = new RectInt[count];
            if (count == 0)
            {
                atlasWidth = 4;
                atlasHeight = 4;
                return;
            }

            int mPad = Math.Max(0, mosaicPadding);
            int sPad = (int)spritePadding;

            var items = new PackItem[count];
            int minW = 1;
            int minH = 1;
            long totalArea = 0;

            for (int i = 0; i < count; i++)
            {
                int sw = Math.Max(1, sourceRects[i].width + sPad);
                int sh = Math.Max(1, sourceRects[i].height + sPad);
                int pw = sw + mPad * 2;
                int ph = sh + mPad * 2;

                items[i] = new PackItem
                {
                    index = i,
                    paddedWidth = pw,
                    paddedHeight = ph,
                    maxSide = Math.Max(pw, ph),
                    area = (long)pw * ph
                };

                if (pw > minW) minW = pw;
                if (ph > minH) minH = ph;
                totalArea += items[i].area;
            }

            Array.Sort(items);

            int sideFromArea = NextPowerOfTwo((int)Math.Ceiling(Math.Sqrt(totalArea)));
            int startW = Math.Max(NextPowerOfTwo(minW), 4);
            int startH = Math.Max(NextPowerOfTwo(minH), 4);

            // Start with square or near-square POT candidate that has >= totalArea
            int w = startW;
            int h = startH;
            if (requireSquare)
            {
                int s = Math.Max(Math.Max(w, h), sideFromArea);
                w = s;
                h = s;
            }
            else
            {
                while ((long)w * h < totalArea)
                {
                    if (w <= h) w <<= 1;
                    else h <<= 1;
                }
            }

            var placedBoxes = new RectInt[count];
            const int maxTextureDimension = 16384;

            while (true)
            {
                if (TryPackInto(items, w, h, placedBoxes))
                    break;

                if (requireSquare)
                {
                    if (w >= maxTextureDimension)
                        throw new InvalidOperationException("Failed to pack sprites within 16384x16384 square atlas.");
                    w <<= 1;
                    h <<= 1;
                }
                else
                {
                    if (w <= h)
                    {
                        if (w >= maxTextureDimension)
                        {
                            if (h >= maxTextureDimension)
                                throw new InvalidOperationException("Failed to pack sprites within 16384x16384 atlas.");
                            h <<= 1;
                        }
                        else
                        {
                            w <<= 1;
                        }
                    }
                    else
                    {
                        if (h >= maxTextureDimension)
                        {
                            if (w >= maxTextureDimension)
                                throw new InvalidOperationException("Failed to pack sprites within 16384x16384 atlas.");
                            w <<= 1;
                        }
                        else
                        {
                            h <<= 1;
                        }
                    }
                }
            }

            atlasWidth = w;
            atlasHeight = h;

            for (int i = 0; i < count; i++)
            {
                int origIdx = items[i].index;
                RectInt box = placedBoxes[i];
                int sw = Math.Max(1, sourceRects[origIdx].width + sPad);
                int sh = Math.Max(1, sourceRects[origIdx].height + sPad);
                packedRects[origIdx] = new RectInt(box.x + mPad, box.y + mPad, sw, sh);
            }
        }

        private static bool TryPackInto(PackItem[] items, int width, int height, RectInt[] placed)
        {
            var root = new ImagePackNode(new RectInt(0, 0, width, height));
            for (int i = 0; i < items.Length; i++)
            {
                if (!root.TryInsert(items[i].index, items[i].paddedWidth, items[i].paddedHeight, out placed[i]))
                    return false;
            }
            return true;
        }

        public static unsafe void BlitToAtlas(
            NativeArray<Color32> src,
            int srcWidth,
            int srcHeight,
            RectInt srcCrop,
            NativeArray<Color32> dst,
            int dstWidth,
            int dstHeight,
            int dstX,
            int dstY)
        {
            if (!src.IsCreated || !dst.IsCreated || srcCrop.width <= 0 || srcCrop.height <= 0)
                return;

            Color32* srcPtr = (Color32*)src.GetUnsafeReadOnlyPtr();
            Color32* dstPtr = (Color32*)dst.GetUnsafePtr();

            int copyW = Math.Min(srcCrop.width, Math.Min(srcWidth - srcCrop.x, dstWidth - dstX));
            int copyH = Math.Min(srcCrop.height, Math.Min(srcHeight - srcCrop.y, dstHeight - dstY));
            if (copyW <= 0 || copyH <= 0)
                return;

            long rowBytes = (long)copyW * sizeof(Color32);
            for (int row = 0; row < copyH; row++)
            {
                int sy = srcCrop.y + row;
                int dy = dstY + row;
                if (sy < 0 || sy >= srcHeight || dy < 0 || dy >= dstHeight)
                    continue;
                Buffer.MemoryCopy(
                    srcPtr + sy * srcWidth + srcCrop.x,
                    dstPtr + dy * dstWidth + dstX,
                    rowBytes,
                    rowBytes);
            }
        }
    }
}
#endif
