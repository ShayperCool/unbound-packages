// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.IO;

/// <summary>
/// Clean-room managed GIF89a encoder with per-frame palette quantization,
/// optional alpha transparency, NETSCAPE2.0 looping, and standard LZW compression.
/// </summary>
internal sealed class GIFWrapper : IDisposable
{
    private const int k_MaxColors = 256;
    private const int k_TransparentIndex = 255;
    private const int k_LzwTableSize = 5003; // Prime hash table size for 12-bit LZW codes
    private static readonly byte[] s_ExtraGrays = { 85, 170, 224 };

    private FileStream m_Stream;
    private int m_Width;
    private int m_Height;
    private bool m_HasAlpha;
    private bool m_Loop;
    private uint m_Quality;
    private bool m_Closed;

    // Reusable scratch buffers to keep per-frame allocations minimal
    private byte[] m_Palette;
    private byte[] m_IndexedPixels;
    private int[] m_HashKeys;
    private int[] m_HashValues;
    private byte[] m_SubBlock;

    public GIFWrapper(string outputPath, int width, int height, bool loop, uint quality, bool hasAlpha)
    {
        if (string.IsNullOrEmpty(outputPath))
            throw new ArgumentException("GIF output path cannot be empty.", nameof(outputPath));
        if (width <= 0 || height <= 0 || width > ushort.MaxValue || height > ushort.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(width), "GIF dimensions must be within [1, 65535].");

        m_Width = width;
        m_Height = height;
        m_Loop = loop;
        m_Quality = Math.Max(1u, Math.Min(100u, quality));
        m_HasAlpha = hasAlpha;

        m_Palette = new byte[k_MaxColors * 3];
        m_IndexedPixels = new byte[width * height];
        m_HashKeys = new int[k_LzwTableSize];
        m_HashValues = new int[k_LzwTableSize];
        m_SubBlock = new byte[256];

        string dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        m_Stream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None, 16384);
        BuildFixedUniformPalette();
        WriteHeader();
    }

    public void AddFrame(byte[] pixels, int bytesPerPixel, int delayCentiseconds, bool flipVertical)
    {
        if (m_Closed || m_Stream == null || pixels == null)
            return;

        int expectedLen = m_Width * m_Height * bytesPerPixel;
        if (pixels.Length < expectedLen)
            return;

        QuantizeFrame(pixels, bytesPerPixel, flipVertical);

        // Graphic Control Extension (GIF89a)
        m_Stream.WriteByte(0x21);
        m_Stream.WriteByte(0xF9);
        m_Stream.WriteByte(0x04);
        byte packedGce = (byte)(m_HasAlpha ? 0x09 : 0x04); // disposal method + optional transparency flag
        m_Stream.WriteByte(packedGce);
        ushort delay = (ushort)Math.Max(1, Math.Min(ushort.MaxValue, delayCentiseconds));
        WriteUInt16LE(delay);
        m_Stream.WriteByte(m_HasAlpha ? (byte)k_TransparentIndex : (byte)0);
        m_Stream.WriteByte(0x00);

        // Image Descriptor (local color table: 256 entries)
        m_Stream.WriteByte(0x2C);
        WriteUInt16LE(0); // left
        WriteUInt16LE(0); // top
        WriteUInt16LE((ushort)m_Width);
        WriteUInt16LE((ushort)m_Height);
        m_Stream.WriteByte(0x87); // local color table flag (bit 7) + size 2^(7+1)=256

        // Local Color Table
        m_Stream.Write(m_Palette, 0, m_Palette.Length);

        // LZW Image Data (minimum code size = 8)
        WriteLzwData(m_IndexedPixels, m_Width * m_Height);
    }

    public void Close()
    {
        if (m_Closed)
            return;
        m_Closed = true;

        if (m_Stream != null)
        {
            m_Stream.WriteByte(0x3B); // GIF trailer
            m_Stream.Flush();
            m_Stream.Dispose();
            m_Stream = null;
        }
    }

    public void Dispose()
    {
        Close();
    }

    private void WriteHeader()
    {
        // "GIF89a"
        m_Stream.WriteByte((byte)'G');
        m_Stream.WriteByte((byte)'I');
        m_Stream.WriteByte((byte)'F');
        m_Stream.WriteByte((byte)'8');
        m_Stream.WriteByte((byte)'9');
        m_Stream.WriteByte((byte)'a');

        // Logical Screen Descriptor (no global color table; each frame writes a local color table)
        WriteUInt16LE((ushort)m_Width);
        WriteUInt16LE((ushort)m_Height);
        m_Stream.WriteByte(0x70); // color resolution = 8 bits/channel, no GCT
        m_Stream.WriteByte(0x00); // background color index
        m_Stream.WriteByte(0x00); // pixel aspect ratio

        if (m_Loop)
        {
            // NETSCAPE2.0 Application Extension for infinite looping
            byte[] netscape =
            {
                0x21, 0xFF, 0x0B,
                (byte)'N', (byte)'E', (byte)'T', (byte)'S', (byte)'C', (byte)'A', (byte)'P', (byte)'E',
                (byte)'2', (byte)'.', (byte)'0',
                0x03, 0x01, 0x00, 0x00, 0x00
            };
            m_Stream.Write(netscape, 0, netscape.Length);
        }
    }

    private void BuildFixedUniformPalette()
    {
        // 6x7x6 RGB cube (252 entries) + 3 grayscale midtones + index 255 reserved for transparency/white
        int idx = 0;
        for (int r = 0; r < 6; r++)
        {
            byte rv = (byte)(r * 51);
            for (int g = 0; g < 7; g++)
            {
                byte gv = (byte)((g * 255) / 6);
                for (int b = 0; b < 6; b++)
                {
                    byte bv = (byte)(b * 51);
                    m_Palette[idx * 3] = rv;
                    m_Palette[idx * 3 + 1] = gv;
                    m_Palette[idx * 3 + 2] = bv;
                    idx++;
                }
            }
        }
        // Extra grayscale stops (252, 253, 254)
        for (int i = 0; i < s_ExtraGrays.Length; i++)
        {
            m_Palette[idx * 3] = s_ExtraGrays[i];
            m_Palette[idx * 3 + 1] = s_ExtraGrays[i];
            m_Palette[idx * 3 + 2] = s_ExtraGrays[i];
            idx++;
        }
        // Index 255
        m_Palette[255 * 3] = 255;
        m_Palette[255 * 3 + 1] = 255;
        m_Palette[255 * 3 + 2] = 255;
    }

    private void QuantizeFrame(byte[] pixels, int bpp, bool flipVertical)
    {
        int w = m_Width;
        int h = m_Height;
        int ditherShift = m_Quality >= 80 ? 1 : 0;

        for (int y = 0; y < h; y++)
        {
            int srcY = flipVertical ? (h - 1 - y) : y;
            int srcRow = srcY * w * bpp;
            int dstRow = y * w;

            for (int x = 0; x < w; x++)
            {
                int srcIdx = srcRow + x * bpp;
                if (m_HasAlpha && bpp >= 4 && pixels[srcIdx + 3] < 128)
                {
                    m_IndexedPixels[dstRow + x] = k_TransparentIndex;
                    continue;
                }

                int bias = ditherShift != 0 ? (((x & 1) ^ (y & 1)) * 12 - 6) : 0;
                int r = ClampByte(pixels[srcIdx] + bias);
                int g = ClampByte(pixels[srcIdx + 1] + bias);
                int b = ClampByte(pixels[srcIdx + 2] + bias);

                int ri = (r * 5 + 127) / 255;
                int gi = (g * 6 + 127) / 255;
                int bi = (b * 5 + 127) / 255;
                m_IndexedPixels[dstRow + x] = (byte)(ri * 42 + gi * 6 + bi);
            }
        }
    }

    private void WriteLzwData(byte[] indices, int pixelCount)
    {
        const int minCodeSize = 8;
        const int clearCode = 1 << minCodeSize;     // 256
        const int eoiCode = clearCode + 1;          // 257
        const int maxCodeLimit = 4096;

        m_Stream.WriteByte(minCodeSize);

        int codeSize = minCodeSize + 1;
        int nextCode = eoiCode + 1;
        int bitBuffer = 0;
        int bitCount = 0;
        int subBlockLen = 0;

        ClearHashTable();
        EmitCode(clearCode, codeSize, ref bitBuffer, ref bitCount, ref subBlockLen);

        if (pixelCount > 0)
        {
            int prefix = indices[0];
            for (int i = 1; i < pixelCount; i++)
            {
                int k = indices[i];
                int key = (prefix << 8) | k;
                int hashIdx = ((k << 4) ^ prefix) % k_LzwTableSize;
                if (hashIdx < 0)
                    hashIdx += k_LzwTableSize;

                bool found = false;
                while (m_HashKeys[hashIdx] != -1)
                {
                    if (m_HashKeys[hashIdx] == key)
                    {
                        prefix = m_HashValues[hashIdx];
                        found = true;
                        break;
                    }
                    hashIdx++;
                    if (hashIdx >= k_LzwTableSize)
                        hashIdx = 0;
                }

                if (!found)
                {
                    EmitCode(prefix, codeSize, ref bitBuffer, ref bitCount, ref subBlockLen);
                    if (nextCode < maxCodeLimit)
                    {
                        m_HashKeys[hashIdx] = key;
                        m_HashValues[hashIdx] = nextCode;
                        if (nextCode == (1 << codeSize) && codeSize < 12)
                            codeSize++;
                        nextCode++;
                    }
                    else
                    {
                        EmitCode(clearCode, codeSize, ref bitBuffer, ref bitCount, ref subBlockLen);
                        ClearHashTable();
                        codeSize = minCodeSize + 1;
                        nextCode = eoiCode + 1;
                    }
                    prefix = k;
                }
            }

            EmitCode(prefix, codeSize, ref bitBuffer, ref bitCount, ref subBlockLen);
        }

        EmitCode(eoiCode, codeSize, ref bitBuffer, ref bitCount, ref subBlockLen);

        if (bitCount > 0)
        {
            m_SubBlock[subBlockLen++] = (byte)(bitBuffer & 0xFF);
            if (subBlockLen == 255)
                FlushSubBlock(ref subBlockLen);
        }

        if (subBlockLen > 0)
            FlushSubBlock(ref subBlockLen);

        m_Stream.WriteByte(0x00); // Block terminator
    }

    private void EmitCode(int code, int codeSize, ref int bitBuffer, ref int bitCount, ref int subBlockLen)
    {
        bitBuffer |= code << bitCount;
        bitCount += codeSize;
        while (bitCount >= 8)
        {
            m_SubBlock[subBlockLen++] = (byte)(bitBuffer & 0xFF);
            bitBuffer >>= 8;
            bitCount -= 8;
            if (subBlockLen == 255)
                FlushSubBlock(ref subBlockLen);
        }
    }

    private void FlushSubBlock(ref int subBlockLen)
    {
        m_Stream.WriteByte((byte)subBlockLen);
        m_Stream.Write(m_SubBlock, 0, subBlockLen);
        subBlockLen = 0;
    }

    private void ClearHashTable()
    {
        for (int i = 0; i < m_HashKeys.Length; i++)
            m_HashKeys[i] = -1;
    }

    private void WriteUInt16LE(ushort val)
    {
        m_Stream.WriteByte((byte)(val & 0xFF));
        m_Stream.WriteByte((byte)((val >> 8) & 0xFF));
    }

    private static int ClampByte(int v) => v < 0 ? 0 : (v > 255 ? 255 : v);
}
