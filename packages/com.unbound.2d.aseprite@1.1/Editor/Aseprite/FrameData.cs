#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;

namespace UnityEditor.U2D.Aseprite
{
    public class FrameData : IDisposable
    {
        private readonly List<BaseChunk> m_Chunks = new List<BaseChunk>();
        private ReadOnlyCollection<BaseChunk> m_ChunksReadOnly;
        private bool m_Disposed;

        public uint noOfBytes { get; private set; }
        public ushort frameDuration { get; private set; }
        public uint chunkCount { get; private set; }

        public ReadOnlyCollection<BaseChunk> chunks =>
            m_ChunksReadOnly ?? (m_ChunksReadOnly = new ReadOnlyCollection<BaseChunk>(m_Chunks));

        internal List<BaseChunk> internalChunks => m_Chunks;

        public FrameData()
        {
        }

        internal bool ReadHeader(BinaryReader reader)
        {
            if (reader.BaseStream.Position + 16 > reader.BaseStream.Length)
                return false;

            noOfBytes = reader.ReadUInt32();
            ushort magic = reader.ReadUInt16();
            if (magic != 0xF1FA)
                return false;

            ushort oldChunkCount = reader.ReadUInt16();
            frameDuration = reader.ReadUInt16();
            AsepriteUtilities.SkipBytes(reader, 2);
            uint newChunkCount = reader.ReadUInt32();
            chunkCount = newChunkCount == 0 ? oldChunkCount : newChunkCount;
            return true;
        }

        internal void AddChunk(BaseChunk chunk)
        {
            m_Chunks.Add(chunk);
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;
            for (int i = 0; i < m_Chunks.Count; i++)
                m_Chunks[i]?.Dispose();
        }
    }
}
#endif
