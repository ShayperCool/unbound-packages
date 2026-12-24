// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEditor.Recorder
{
    internal static class ImageWriterHelper
    {
        public static byte[] EncodeTexture(
            Texture2D texture,
            ImageRecorderSettings.ImageRecorderOutputFormat format,
            int jpegQuality,
            CompressionUtility.EXRCompressionType exrCompression)
        {
            if (texture == null)
                return Array.Empty<byte>();

            switch (format)
            {
                case ImageRecorderSettings.ImageRecorderOutputFormat.PNG:
                    return texture.EncodeToPNG();
                case ImageRecorderSettings.ImageRecorderOutputFormat.JPEG:
                    return texture.EncodeToJPG(Mathf.Clamp(jpegQuality, 1, 100));
                case ImageRecorderSettings.ImageRecorderOutputFormat.EXR:
                    return texture.EncodeToEXR(CompressionUtility.ToTexture2DExrFlags(exrCompression));
                default:
                    throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported image output format.");
            }
        }

        public static byte[] EncodeRawBytes(
            NativeArray<byte> rawData,
            GraphicsFormat graphicsFormat,
            uint width,
            uint height,
            ImageRecorderSettings.ImageRecorderOutputFormat format,
            int jpegQuality,
            CompressionUtility.EXRCompressionType exrCompression)
        {
            if (!rawData.IsCreated || rawData.Length == 0 || width == 0 || height == 0)
                return Array.Empty<byte>();

            NativeArray<byte> encoded;
            switch (format)
            {
                case ImageRecorderSettings.ImageRecorderOutputFormat.PNG:
                    encoded = ImageConversion.EncodeNativeArrayToPNG(rawData, graphicsFormat, width, height);
                    break;
                case ImageRecorderSettings.ImageRecorderOutputFormat.JPEG:
                    encoded = ImageConversion.EncodeNativeArrayToJPG(rawData, graphicsFormat, width, height, 0, Mathf.Clamp(jpegQuality, 1, 100));
                    break;
                case ImageRecorderSettings.ImageRecorderOutputFormat.EXR:
                    encoded = ImageConversion.EncodeNativeArrayToEXR(rawData, graphicsFormat, width, height, 0, CompressionUtility.ToTexture2DExrFlags(exrCompression));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported image output format.");
            }

            try
            {
                return encoded.IsCreated ? encoded.ToArray() : Array.Empty<byte>();
            }
            finally
            {
                if (encoded.IsCreated)
                    encoded.Dispose();
            }
        }

        public static void WriteBytesToFile(string absolutePath, byte[] data)
        {
            if (string.IsNullOrEmpty(absolutePath) || data == null || data.Length == 0)
                return;

            string dir = Path.GetDirectoryName(absolutePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllBytes(absolutePath, data);
        }

        /// <summary>
        /// Writes a standard OpenEXR 2.0 multi-part 16-bit half-float scanline file containing
        /// every supplied named AOV part (per Academy Software Foundation OpenEXR 2.0 spec).
        /// </summary>
        public static void WriteMultiPartExr(string absolutePath, IReadOnlyList<(string partName, int width, int height, byte[] rgbaHalfBytes)> parts)
        {
            if (string.IsNullOrEmpty(absolutePath) || parts == null || parts.Count == 0)
                return;

            string dir = Path.GetDirectoryName(absolutePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            using (var fs = new FileStream(absolutePath, FileMode.Create, FileAccess.Write, FileShare.None, 65536))
            using (var bw = new BinaryWriter(fs, Encoding.ASCII))
            {
                // OpenEXR magic (0x01312f76 LE -> 76 2F 31 01)
                bw.Write((byte)0x76);
                bw.Write((byte)0x2F);
                bw.Write((byte)0x31);
                bw.Write((byte)0x01);

                // Version 2 + Multi-Part flag (0x1000)
                bw.Write(2u | 0x1000u);

                // Emit one header per part
                for (int p = 0; p < parts.Count; p++)
                {
                    var part = parts[p];
                    WriteExrChannelsAttr(bw);
                    WriteExrIntAttr(bw, "chunkCount", part.height);
                    WriteExrByteAttr(bw, "compression", "compression", 0); // NO_COMPRESSION (uncompressed scanline)
                    WriteExrBox2iAttr(bw, "dataWindow", 0, 0, part.width - 1, part.height - 1);
                    WriteExrBox2iAttr(bw, "displayWindow", 0, 0, part.width - 1, part.height - 1);
                    WriteExrByteAttr(bw, "lineOrder", "lineOrder", 0); // INCREASING_Y
                    WriteExrStringAttr(bw, "name", string.IsNullOrEmpty(part.partName) ? ("part" + p) : part.partName);
                    WriteExrFloatAttr(bw, "pixelAspectRatio", 1.0f);
                    WriteExrV2fAttr(bw, "screenWindowCenter", 0.0f, 0.0f);
                    WriteExrFloatAttr(bw, "screenWindowWidth", 1.0f);
                    WriteExrStringAttr(bw, "type", "scanlineimage");
                    bw.Write((byte)0); // end of part header
                }
                bw.Write((byte)0); // end of all headers

                // Reserve offset tables for each part
                long[] offsetTablePositions = new long[parts.Count];
                ulong[][] chunkOffsets = new ulong[parts.Count][];
                for (int p = 0; p < parts.Count; p++)
                {
                    offsetTablePositions[p] = fs.Position;
                    int h = parts[p].height;
                    chunkOffsets[p] = new ulong[h];
                    for (int y = 0; y < h; y++)
                        bw.Write(0UL);
                }

                // Write multi-part scanline chunks (channel order alphabetical: A, B, G, R; top-to-bottom Y)
                byte[] scanlineBuf = null;
                for (int p = 0; p < parts.Count; p++)
                {
                    var part = parts[p];
                    int w = part.width;
                    int h = part.height;
                    int scanlineBytes = w * 4 * 2; // 4 channels * 2 bytes (HALF)
                    if (scanlineBuf == null || scanlineBuf.Length < scanlineBytes)
                        scanlineBuf = new byte[scanlineBytes];

                    byte[] src = part.rgbaHalfBytes;
                    int rowStride = w * 8;
                    int chanStride = w * 2;

                    for (int y = 0; y < h; y++)
                    {
                        chunkOffsets[p][y] = (ulong)fs.Position;
                        // Flip from Unity bottom-left to OpenEXR top-left
                        int srcRow = (h - 1 - y) * rowStride;
                        for (int x = 0; x < w; x++)
                        {
                            int sIdx = srcRow + x * 8;
                            int dOfs = x * 2;
                            // A (channel 0)
                            scanlineBuf[dOfs] = src[sIdx + 6];
                            scanlineBuf[dOfs + 1] = src[sIdx + 7];
                            // B (channel 1)
                            scanlineBuf[chanStride + dOfs] = src[sIdx + 4];
                            scanlineBuf[chanStride + dOfs + 1] = src[sIdx + 5];
                            // G (channel 2)
                            scanlineBuf[chanStride * 2 + dOfs] = src[sIdx + 2];
                            scanlineBuf[chanStride * 2 + dOfs + 1] = src[sIdx + 3];
                            // R (channel 3)
                            scanlineBuf[chanStride * 3 + dOfs] = src[sIdx];
                            scanlineBuf[chanStride * 3 + dOfs + 1] = src[sIdx + 1];
                        }

                        bw.Write(p);             // part number (multi-part chunk prefix)
                        bw.Write(y);             // scanline Y
                        bw.Write(scanlineBytes); // packed data size
                        bw.Write(scanlineBuf, 0, scanlineBytes);
                    }
                }

                // Patch offset tables
                for (int p = 0; p < parts.Count; p++)
                {
                    fs.Seek(offsetTablePositions[p], SeekOrigin.Begin);
                    for (int y = 0; y < chunkOffsets[p].Length; y++)
                        bw.Write(chunkOffsets[p][y]);
                }
                bw.Flush();
            }
        }

        private static void WriteCString(BinaryWriter bw, string s)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(s);
            bw.Write(bytes);
            bw.Write((byte)0);
        }

        private static void WriteExrChannelsAttr(BinaryWriter bw)
        {
            WriteCString(bw, "channels");
            WriteCString(bw, "chlist");
            // 4 channels ("A","B","G","R"), each = 2 bytes name + 16 bytes metadata = 18 bytes, + 1 null terminator = 73 bytes
            bw.Write(73);
            string[] names = { "A", "B", "G", "R" };
            for (int i = 0; i < names.Length; i++)
            {
                WriteCString(bw, names[i]);
                bw.Write(1);       // pixelType = HALF (1)
                bw.Write((byte)0); // pLinear
                bw.Write((byte)0); bw.Write((byte)0); bw.Write((byte)0); // reserved
                bw.Write(1);       // xSampling
                bw.Write(1);       // ySampling
            }
            bw.Write((byte)0);
        }

        private static void WriteExrIntAttr(BinaryWriter bw, string name, int value)
        {
            WriteCString(bw, name);
            WriteCString(bw, "int");
            bw.Write(4);
            bw.Write(value);
        }

        private static void WriteExrFloatAttr(BinaryWriter bw, string name, float value)
        {
            WriteCString(bw, name);
            WriteCString(bw, "float");
            bw.Write(4);
            bw.Write(value);
        }

        private static void WriteExrV2fAttr(BinaryWriter bw, string name, float x, float y)
        {
            WriteCString(bw, name);
            WriteCString(bw, "v2f");
            bw.Write(8);
            bw.Write(x);
            bw.Write(y);
        }

        private static void WriteExrByteAttr(BinaryWriter bw, string name, string typeName, byte value)
        {
            WriteCString(bw, name);
            WriteCString(bw, typeName);
            bw.Write(1);
            bw.Write(value);
        }

        private static void WriteExrBox2iAttr(BinaryWriter bw, string name, int xMin, int yMin, int xMax, int yMax)
        {
            WriteCString(bw, name);
            WriteCString(bw, "box2i");
            bw.Write(16);
            bw.Write(xMin);
            bw.Write(yMin);
            bw.Write(xMax);
            bw.Write(yMax);
        }

        private static void WriteExrStringAttr(BinaryWriter bw, string name, string value)
        {
            byte[] valBytes = Encoding.ASCII.GetBytes(value);
            WriteCString(bw, name);
            WriteCString(bw, "string");
            bw.Write(valBytes.Length);
            bw.Write(valBytes);
        }
    }
}
