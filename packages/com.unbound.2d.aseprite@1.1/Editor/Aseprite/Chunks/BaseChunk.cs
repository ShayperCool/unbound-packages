#if UNITY_EDITOR
using System;
using System.Buffers;
using System.IO;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    public enum ChunkTypes
    {
        None = 0x0000,
        OldPalette = 0x0004,
        OldPalette2 = 0x0011,
        Layer = 0x2004,
        Cell = 0x2005,
        CellExtra = 0x2006,
        ColorProfile = 0x2007,
        ExternalFiles = 0x2008,
        Mask = 0x2016,
        Path = 0x2017,
        Tags = 0x2018,
        Palette = 0x2019,
        UserData = 0x2020,
        Slice = 0x2022,
        Tileset = 0x2023
    }

    public class ChunkHeader
    {
        public const int stride = 6;

        public uint chunkSize { get; private set; }
        public ChunkTypes chunkType { get; private set; }

        public ChunkHeader()
        {
        }

        internal void Read(BinaryReader reader)
        {
            chunkSize = reader.ReadUInt32();
            chunkType = (ChunkTypes)reader.ReadUInt16();
        }
    }

    public abstract class BaseChunk : IDisposable
    {
        protected readonly uint m_ChunkSize;

        public virtual ChunkTypes chunkType => ChunkTypes.None;

        protected BaseChunk(uint chunkSize)
        {
            m_ChunkSize = chunkSize;
        }

        internal bool Read(BinaryReader reader)
        {
            if (m_ChunkSize < ChunkHeader.stride)
                return false;

            long payloadSizeLong = (long)m_ChunkSize - ChunkHeader.stride;
            if (reader.BaseStream.CanSeek && payloadSizeLong > reader.BaseStream.Length - reader.BaseStream.Position)
            {
                Debug.LogError($"Failed to read Aseprite chunk {chunkType}: chunk size ({m_ChunkSize}) exceeds remaining stream length.");
                return false;
            }
            if (payloadSizeLong > int.MaxValue)
            {
                Debug.LogError($"Failed to read Aseprite chunk {chunkType}: chunk size ({m_ChunkSize}) exceeds maximum buffer size.");
                return false;
            }

            int payloadSize = (int)payloadSizeLong;
            if (payloadSize == 0)
            {
                try
                {
                    using var emptyMs = new MemoryStream(Array.Empty<byte>(), writable: false);
                    using var emptyReader = new BinaryReader(emptyMs);
                    InternalRead(emptyReader);
                    return true;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Failed to read Aseprite chunk {chunkType}: {ex.Message}");
                    return false;
                }
            }

            byte[] buffer = ArrayPool<byte>.Shared.Rent(payloadSize);
            try
            {
                int totalRead = 0;
                while (totalRead < payloadSize)
                {
                    int n = reader.Read(buffer, totalRead, payloadSize - totalRead);
                    if (n <= 0)
                        throw new EndOfStreamException($"Unexpected end of stream reading chunk {chunkType}.");
                    totalRead += n;
                }

                using var ms = new MemoryStream(buffer, 0, payloadSize, writable: false);
                using var chunkReader = new BinaryReader(ms);
                InternalRead(chunkReader);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to read Aseprite chunk {chunkType}: {ex.Message}");
                return false;
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }

        protected abstract void InternalRead(BinaryReader reader);

        public virtual void Dispose()
        {
        }
    }
}
#endif
