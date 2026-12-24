using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace UnityEditor.U2D.Common
{
    [BurstCompile]
    internal static unsafe class ImagePacker
    {
        private const long k_MaxDimension = 1L << 29;

        private static long NextPowerOfTwo(long v)
        {
            if (v <= 1L) return 1L;
            if (v > k_MaxDimension)
                throw new ArgumentException($"Packed dimension {v} exceeds maximum supported texture bounds.");
            v--;
            v |= v >> 1;
            v |= v >> 2;
            v |= v >> 4;
            v |= v >> 8;
            v |= v >> 16;
            v |= v >> 32;
            long res = v + 1L;
            if (res > k_MaxDimension)
                throw new ArgumentException($"Packed dimension {res} exceeds maximum supported texture bounds.");
            return res;
        }

        private static bool TryPackIntoBin(
            ImagePackNode packer,
            RectInt[] rects,
            int[] order,
            int count,
            long pad,
            long pad2,
            long binWidth,
            long binHeight,
            RectInt[] candidate,
            out long usedW,
            out long usedH)
        {
            packer.Reset(new RectInt(0, 0, (int)binWidth, (int)binHeight));
            usedW = 1;
            usedH = 1;

            for (int k = 0; k < count; k++)
            {
                int idx = order[k];
                int rw = Math.Max(0, rects[idx].width);
                int rh = Math.Max(0, rects[idx].height);
                long slotW = rw + pad2;
                long slotH = rh + pad2;

                if (slotW == 0 || slotH == 0)
                {
                    candidate[idx] = new RectInt(0, 0, rw, rh);
                    if (rw > usedW) usedW = rw;
                    if (rh > usedH) usedH = rh;
                    continue;
                }

                if (!packer.Insert((int)slotW, (int)slotH, out RectInt slot))
                    return false;

                candidate[idx] = new RectInt(slot.x + (int)pad, slot.y + (int)pad, rw, rh);
                if (slot.xMax > usedW) usedW = slot.xMax;
                if (slot.yMax > usedH) usedH = slot.yMax;
            }

            return true;
        }

        public static void Pack(
            RectInt[] rects,
            int padding,
            out RectInt[] outPackedRects,
            out int outPackedWidth,
            out int outPackedHeight,
            bool requireSquarePOT = false)
        {
            if (rects == null || rects.Length == 0)
            {
                outPackedRects = Array.Empty<RectInt>();
                outPackedWidth = 0;
                outPackedHeight = 0;
                return;
            }

            int count = rects.Length;
            long pad = Math.Max(0L, (long)padding);
            long pad2 = pad * 2L;
            if (pad2 > k_MaxDimension)
                throw new ArgumentException($"Padding {padding} exceeds maximum supported texture bounds.");

            int[] order = new int[count];
            long totalArea = 0;
            long maxW = 1;
            long maxH = 1;

            for (int i = 0; i < count; i++)
            {
                order[i] = i;
                long rw = Math.Max(0L, (long)rects[i].width);
                long rh = Math.Max(0L, (long)rects[i].height);
                long pw = rw + pad2;
                long ph = rh + pad2;
                if (pw > k_MaxDimension || ph > k_MaxDimension)
                    throw new ArgumentException($"Padded rectangle dimensions {pw}x{ph} exceed maximum supported bounds.");

                if (pw > 0 && ph > long.MaxValue / pw)
                    throw new ArgumentException("Total packed area overflows Int64.");
                long area = pw * ph;
                if (totalArea > long.MaxValue - area)
                    throw new ArgumentException("Total packed area overflows Int64.");
                totalArea += area;

                if (pw > maxW) maxW = pw;
                if (ph > maxH) maxH = ph;
            }

            // Sort largest unpadded sprite area first (breaking ties by input index)
            // so padding does not skew wide/thin sprites ahead of larger square sprites.
            Array.Sort(order, (a, b) =>
            {
                long wa = Math.Max(0L, (long)rects[a].width);
                long ha = Math.Max(0L, (long)rects[a].height);
                long wb = Math.Max(0L, (long)rects[b].width);
                long hb = Math.Max(0L, (long)rects[b].height);
                long aa = wa * ha;
                long ab = wb * hb;
                int cmp = ab.CompareTo(aa);
                return cmp != 0 ? cmp : a.CompareTo(b);
            });

            var packer = new ImagePackNode(default, Math.Max(16, count * 2 + 1));
            var candidate = new RectInt[count];

            if (requireSquarePOT)
            {
                long targetSide = (long)Math.Ceiling(Math.Sqrt((double)totalArea));
                long side = NextPowerOfTwo(Math.Max(Math.Max(maxW, maxH), Math.Max(1L, targetSide)));

                while (side <= k_MaxDimension)
                {
                    if (TryPackIntoBin(packer, rects, order, count, pad, pad2, side, side, candidate, out long usedW, out long usedH))
                    {
                        long outSide = Math.Max(NextPowerOfTwo(usedW), NextPowerOfTwo(usedH));
                        outPackedRects = candidate;
                        outPackedWidth = (int)outSide;
                        outPackedHeight = (int)outSide;
                        return;
                    }

                    if (side >= k_MaxDimension)
                        break;
                    side <<= 1;
                }
            }
            else
            {
                long bw = NextPowerOfTwo(maxW);
                long bh = NextPowerOfTwo(maxH);

                while (bw <= long.MaxValue / bh && bw * bh < totalArea)
                {
                    if (bw <= bh)
                    {
                        if (bw >= k_MaxDimension) break;
                        bw <<= 1;
                    }
                    else
                    {
                        if (bh >= k_MaxDimension) break;
                        bh <<= 1;
                    }
                }

                while (bw <= k_MaxDimension && bh <= k_MaxDimension)
                {
                    if (TryPackIntoBin(packer, rects, order, count, pad, pad2, bw, bh, candidate, out long usedW, out long usedH))
                    {
                        outPackedRects = candidate;
                        outPackedWidth = (int)NextPowerOfTwo(usedW);
                        outPackedHeight = (int)NextPowerOfTwo(usedH);
                        return;
                    }

                    // Before doubling atlas area, try the transposed orientation of equal POT area when valid.
                    if (bw != bh && bh >= maxW && bw >= maxH && bh <= k_MaxDimension && bw <= k_MaxDimension)
                    {
                        if (TryPackIntoBin(packer, rects, order, count, pad, pad2, bh, bw, candidate, out usedW, out usedH))
                        {
                            outPackedRects = candidate;
                            outPackedWidth = (int)NextPowerOfTwo(usedW);
                            outPackedHeight = (int)NextPowerOfTwo(usedH);
                            return;
                        }
                    }

                    if (bw <= bh)
                    {
                        if (bw >= k_MaxDimension)
                        {
                            if (bh >= k_MaxDimension) break;
                            bh <<= 1;
                        }
                        else
                        {
                            bw <<= 1;
                        }
                    }
                    else
                    {
                        if (bh >= k_MaxDimension)
                        {
                            if (bw >= k_MaxDimension) break;
                            bw <<= 1;
                        }
                        else
                        {
                            bh <<= 1;
                        }
                    }
                }
            }

            throw new ArgumentException("Unable to pack rectangles within maximum texture bounds.");
        }

        public static void Pack(
            NativeArray<Color32>[] buffers,
            int[] width,
            int[] height,
            int padding,
            uint spriteSizeExpand,
            out NativeArray<Color32> outPackedBuffer,
            out int outPackedBufferWidth,
            out int outPackedBufferHeight,
            out RectInt[] outPackedRect,
            out Vector2Int[] outUVTransform,
            bool requireSquarePOT = false)
        {
            outPackedBuffer = default;
            outPackedBufferWidth = 0;
            outPackedBufferHeight = 0;

            if (buffers == null || buffers.Length == 0)
            {
                outPackedRect = Array.Empty<RectInt>();
                outUVTransform = Array.Empty<Vector2Int>();
                return;
            }

            int count = buffers.Length;
            if (width == null || height == null || width.Length != count || height.Length != count)
                throw new ArgumentException("Buffer, width, and height arrays must have the same length.");

            RectInt[] tightRects = new RectInt[count];
            RectInt[] packInput = new RectInt[count];
            long expand = spriteSizeExpand;

            for (int i = 0; i < count; i++)
            {
                RectInt tight = FindTightRectJob.FindTightRect(buffers[i], width[i], height[i]);
                tightRects[i] = tight;
                if (tight.width > 0 && tight.height > 0)
                {
                    long ew = tight.width + expand;
                    long eh = tight.height + expand;
                    if (ew > k_MaxDimension || eh > k_MaxDimension)
                        throw new ArgumentException($"Expanded sprite dimensions {ew}x{eh} overflow maximum supported bounds.");
                    packInput[i] = new RectInt(0, 0, (int)ew, (int)eh);
                }
                else
                {
                    packInput[i] = new RectInt(0, 0, 0, 0);
                }
            }

            Pack(packInput, padding, out outPackedRect, out outPackedBufferWidth, out outPackedBufferHeight, requireSquarePOT);

            long pixelCount = (long)outPackedBufferWidth * outPackedBufferHeight;
            if (pixelCount > int.MaxValue || pixelCount < 0)
            {
                outPackedBuffer = default;
                throw new ArgumentException($"Packed buffer dimensions {outPackedBufferWidth}x{outPackedBufferHeight} overflow Int32.");
            }

            outUVTransform = new Vector2Int[count];
            for (int i = 0; i < count; i++)
            {
                int ox = (outPackedRect[i].width - tightRects[i].width) / 2;
                int oy = (outPackedRect[i].height - tightRects[i].height) / 2;
                outUVTransform[i] = new Vector2Int(
                    outPackedRect[i].x + ox - tightRects[i].x,
                    outPackedRect[i].y + oy - tightRects[i].y);
            }

            outPackedBuffer = new NativeArray<Color32>((int)pixelCount, Allocator.Persistent, NativeArrayOptions.ClearMemory);
            try
            {
                Blit(outPackedBuffer, outPackedRect, outPackedBufferWidth, buffers, tightRects, width, padding);
            }
            catch
            {
                if (outPackedBuffer.IsCreated)
                    outPackedBuffer.Dispose();
                outPackedBuffer = default;
                throw;
            }
        }

        public static void Blit(
            NativeArray<Color32> buffer,
            RectInt[] blitToArea,
            int bufferBytesPerRow,
            NativeArray<Color32>[] originalBuffer,
            RectInt[] blitFromArea,
            int[] bytesPerRow,
            int padding)
        {
            if (!buffer.IsCreated || blitToArea == null || originalBuffer == null || blitFromArea == null || bytesPerRow == null)
                return;
            if (bufferBytesPerRow <= 0)
                return;

            int count = Math.Min(Math.Min(blitToArea.Length, originalBuffer.Length), Math.Min(blitFromArea.Length, bytesPerRow.Length));
            Color32* dstBase = (Color32*)NativeArrayUnsafeUtility.GetUnsafePtr(buffer);
            long dstTotal = buffer.Length;
            long dstStride = bufferBytesPerRow;
            int colorSize = UnsafeUtility.SizeOf<Color32>();

            for (int i = 0; i < count; i++)
            {
                if (!originalBuffer[i].IsCreated)
                    continue;

                int srcStrideInt = bytesPerRow[i];
                if (srcStrideInt <= 0)
                    continue;
                long srcStride = srcStrideInt;

                RectInt srcRect = blitFromArea[i];
                RectInt dstRect = blitToArea[i];
                int copyW = Math.Min(srcRect.width, dstRect.width);
                int copyH = Math.Min(srcRect.height, dstRect.height);
                if (copyW <= 0 || copyH <= 0)
                    continue;

                int dstOffsetX = dstRect.x + (dstRect.width - copyW) / 2;
                int dstOffsetY = dstRect.y + (dstRect.height - copyH) / 2;

                // Prevent negative coordinates or horizontal scanline wraparound.
                if (srcRect.x < 0 || (long)srcRect.x + copyW > srcStride)
                    continue;
                if (dstOffsetX < 0 || (long)dstOffsetX + copyW > dstStride)
                    continue;

                long srcTotal = originalBuffer[i].Length;
                Color32* srcBase = (Color32*)NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(originalBuffer[i]);
                long rowBytes = (long)copyW * colorSize;

                for (int y = 0; y < copyH; y++)
                {
                    long sy = (long)srcRect.y + y;
                    long dy = (long)dstOffsetY + y;
                    if (sy < 0 || dy < 0)
                        continue;

                    long srcIndex = sy * srcStride + srcRect.x;
                    long dstIndex = dy * dstStride + dstOffsetX;
                    if (srcIndex < 0 || srcIndex + copyW > srcTotal) continue;
                    if (dstIndex < 0 || dstIndex + copyW > dstTotal) continue;
                    UnsafeUtility.MemCpy(dstBase + dstIndex, srcBase + srcIndex, rowBytes);
                }
            }
        }
    }
}
