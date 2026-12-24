#if UNITY_EDITOR
using System;
using System.Buffers;
using System.IO;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    public enum CellTypes
    {
        RawImage = 0,
        LinkedCell = 1,
        CompressedImage = 2,
        CompressedTileMap = 3
    }

    public class CellChunk : BaseChunk
    {
        private readonly ushort m_ColorDepth;
        private readonly IPaletteProvider m_PaletteProvider;
        private readonly byte m_AlphaPaletteEntry;
        private NativeArray<Color32> m_Image;
        private bool m_Disposed;

        public override ChunkTypes chunkType => ChunkTypes.Cell;

        public ushort layerIndex { get; private set; }
        public short posX { get; private set; }
        public short posY { get; private set; }
        public byte opacity { get; private set; }
        public CellTypes cellType { get; private set; }
        public ushort width { get; private set; }
        public ushort height { get; private set; }
        public int linkedToFrame { get; private set; } = -1;
        public NativeArray<Color32> image => m_Image;
        public UserDataChunk dataChunk { get; set; }

        internal short zIndex { get; private set; }

        internal CellChunk(uint chunkSize, ushort colorDepth, IPaletteProvider paletteProvider, byte alphaPaletteEntry)
            : base(chunkSize)
        {
            m_ColorDepth = colorDepth;
            m_PaletteProvider = paletteProvider;
            m_AlphaPaletteEntry = alphaPaletteEntry;
        }

        protected override void InternalRead(BinaryReader reader)
        {
            layerIndex = reader.ReadUInt16();
            posX = reader.ReadInt16();
            posY = reader.ReadInt16();
            opacity = reader.ReadByte();
            cellType = (CellTypes)reader.ReadUInt16();
            zIndex = reader.ReadInt16();
            AsepriteUtilities.SkipBytes(reader, 5);

            switch (cellType)
            {
                case CellTypes.RawImage:
                    ReadRawImage(reader);
                    break;
                case CellTypes.LinkedCell:
                    linkedToFrame = reader.ReadUInt16();
                    break;
                case CellTypes.CompressedImage:
                    ReadCompressedImage(reader);
                    break;
                case CellTypes.CompressedTileMap:
                    ReadCompressedTileMap(reader);
                    break;
                default:
                    throw new InvalidDataException($"Unknown Aseprite cell type: {(int)cellType}.");
            }
        }

        private void ReadRawImage(BinaryReader reader)
        {
            width = reader.ReadUInt16();
            height = reader.ReadUInt16();
            long pixelCountLong = (long)width * height;
            if (pixelCountLong <= 0)
                return;
            if (pixelCountLong > 16384L * 16384L)
                throw new InvalidDataException($"Aseprite cel dimensions ({width}x{height}) exceed supported limit.");

            int pixelCount = (int)pixelCountLong;
            int bpp = BytesPerPixel();
            long expectedBytesLong = pixelCountLong * bpp;
            if (expectedBytesLong > int.MaxValue || (reader.BaseStream.CanSeek && expectedBytesLong > reader.BaseStream.Length - reader.BaseStream.Position))
                throw new EndOfStreamException("Truncated raw image pixel data in Aseprite cel chunk.");

            int expectedBytes = (int)expectedBytesLong;
            byte[] raw = ArrayPool<byte>.Shared.Rent(expectedBytes);
            try
            {
                int totalRead = 0;
                while (totalRead < expectedBytes)
                {
                    int n = reader.Read(raw, totalRead, expectedBytes - totalRead);
                    if (n <= 0)
                        throw new EndOfStreamException("Truncated raw image pixel data in Aseprite cel chunk.");
                    totalRead += n;
                }
                DecodePixelsToNativeArray(raw, pixelCount);
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(raw);
            }
        }

        private void ReadCompressedImage(BinaryReader reader)
        {
            width = reader.ReadUInt16();
            height = reader.ReadUInt16();
            long pixelCountLong = (long)width * height;
            if (pixelCountLong <= 0)
                return;
            if (pixelCountLong > 16384L * 16384L)
                throw new InvalidDataException($"Aseprite cel dimensions ({width}x{height}) exceed supported limit.");

            int pixelCount = (int)pixelCountLong;
            long remainingLong = reader.BaseStream.Length - reader.BaseStream.Position;
            if (remainingLong <= 0 || remainingLong > int.MaxValue)
                throw new EndOfStreamException("Missing compressed pixel payload in Aseprite cel chunk.");

            int remaining = (int)remainingLong;
            int bpp = BytesPerPixel();
            long expectedBytesLong = pixelCountLong * bpp;
            if (expectedBytesLong > int.MaxValue)
                throw new InvalidDataException($"Aseprite cel buffer size ({expectedBytesLong}) exceeds maximum array size.");

            int expectedBytes = (int)expectedBytesLong;
            byte[] compressed = ArrayPool<byte>.Shared.Rent(remaining);
            byte[] raw = ArrayPool<byte>.Shared.Rent(expectedBytes);
            try
            {
                int totalRead = 0;
                while (totalRead < remaining)
                {
                    int n = reader.Read(compressed, totalRead, remaining - totalRead);
                    if (n <= 0)
                        break;
                    totalRead += n;
                }

                int decompressed = Zlib.Decompress(compressed, 0, totalRead, raw, expectedBytes);
                if (decompressed < expectedBytes)
                    Array.Clear(raw, decompressed, expectedBytes - decompressed);

                DecodePixelsToNativeArray(raw, pixelCount);
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(compressed);
                ArrayPool<byte>.Shared.Return(raw);
            }
        }

        private void ReadCompressedTileMap(BinaryReader reader)
        {
            width = reader.ReadUInt16();
            height = reader.ReadUInt16();
            reader.ReadUInt16(); // bitsPerTile
            reader.ReadUInt32(); // bitmask for tile ID
            reader.ReadUInt32(); // bitmask for X flip
            reader.ReadUInt32(); // bitmask for Y flip
            reader.ReadUInt32(); // bitmask for diagonal flip
            AsepriteUtilities.SkipBytes(reader, 10);

            int remaining = (int)(reader.BaseStream.Length - reader.BaseStream.Position);
            if (remaining > 0)
            {
                byte[] compressed = ArrayPool<byte>.Shared.Rent(remaining);
                try
                {
                    int totalRead = 0;
                    while (totalRead < remaining)
                    {
                        int n = reader.Read(compressed, totalRead, remaining - totalRead);
                        if (n <= 0)
                            break;
                        totalRead += n;
                    }
                    Zlib.DecompressAndDiscard(compressed, 0, totalRead);
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(compressed);
                }
            }
        }

        private int BytesPerPixel()
        {
            switch (m_ColorDepth)
            {
                case 32: return 4;
                case 16: return 2;
                case 8: return 1;
                default:
                    throw new InvalidDataException($"Unsupported Aseprite color depth: {m_ColorDepth}.");
            }
        }

        private unsafe void DecodePixelsToNativeArray(byte[] raw, int pixelCount)
        {
            var native = new NativeArray<Color32>(pixelCount, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            try
            {
                Color32* dst = (Color32*)native.GetUnsafePtr();
                fixed (byte* src = raw)
                {
                    if (m_ColorDepth == 32)
                    {
                        Buffer.MemoryCopy(src, dst, (long)pixelCount * 4, (long)pixelCount * 4);
                    }
                    else if (m_ColorDepth == 16)
                    {
                        for (int i = 0; i < pixelCount; i++)
                        {
                            byte v = src[i * 2];
                            byte a = src[i * 2 + 1];
                            dst[i] = new Color32(v, v, v, a);
                        }
                    }
                    else if (m_ColorDepth == 8)
                    {
                        // Pre-resolve 256-entry LUT on stack for O(1) branchless per-pixel indexed decoding
                        Color32* lut = stackalloc Color32[256];
                        for (int c = 0; c < 256; c++)
                        {
                            if (c == m_AlphaPaletteEntry)
                                lut[c] = new Color32(0, 0, 0, 0);
                            else if (m_PaletteProvider != null && m_PaletteProvider.TryGetColor(c, out Color32 col))
                                lut[c] = col;
                            else
                                lut[c] = new Color32(0, 0, 0, 0);
                        }

                        for (int i = 0; i < pixelCount; i++)
                            dst[i] = lut[src[i]];
                    }
                }
                m_Image = native;
            }
            catch
            {
                if (native.IsCreated)
                    native.Dispose();
                throw;
            }
        }

        public override void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;
            if (m_Image.IsCreated)
                m_Image.Dispose();
        }
    }
}
#endif
