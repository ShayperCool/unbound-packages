#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;

namespace UnityEditor.U2D.Aseprite
{
    public class AsepriteFile : IDisposable
    {
        internal const uint HeaderFlagLayerOpacityValid = 1u << 0;
        internal const uint HeaderFlagLayersHaveUuid = 1u << 2;

        private readonly List<FrameData> m_FrameData = new List<FrameData>();
        private ReadOnlyCollection<FrameData> m_FrameDataReadOnly;
        private bool m_Disposed;

        public uint fileSize { get; private set; }
        public ushort noOfFrames { get; private set; }
        public ushort width { get; private set; }
        public ushort height { get; private set; }
        public ushort colorDepth { get; private set; }
        public ushort animSpeed { get; private set; }
        public byte alphaPaletteEntry { get; private set; }
        public ushort noOfColors { get; private set; }
        public byte pixelWidth { get; private set; }
        public byte pixelHeight { get; private set; }
        public short gridPosX { get; private set; }
        public short gridPosY { get; private set; }
        public ushort gridWidth { get; private set; }
        public ushort gridHeight { get; private set; }

        public ReadOnlyCollection<FrameData> frameData =>
            m_FrameDataReadOnly ?? (m_FrameDataReadOnly = new ReadOnlyCollection<FrameData>(m_FrameData));

        internal uint headerFlags { get; private set; }
        internal List<FrameData> internalFrameData => m_FrameData;

        public AsepriteFile()
        {
        }

        internal bool ReadHeader(BinaryReader reader)
        {
            if (reader.BaseStream.Length - reader.BaseStream.Position < 128)
                return false;

            fileSize = reader.ReadUInt32();
            ushort magic = reader.ReadUInt16();
            if (magic != 0xA5E0)
                return false;

            noOfFrames = reader.ReadUInt16();
            width = reader.ReadUInt16();
            height = reader.ReadUInt16();
            colorDepth = reader.ReadUInt16();
            headerFlags = reader.ReadUInt32();
            animSpeed = reader.ReadUInt16();
            AsepriteUtilities.SkipBytes(reader, 8);
            alphaPaletteEntry = reader.ReadByte();
            AsepriteUtilities.SkipBytes(reader, 3);
            noOfColors = reader.ReadUInt16();
            pixelWidth = reader.ReadByte();
            pixelHeight = reader.ReadByte();
            gridPosX = reader.ReadInt16();
            gridPosY = reader.ReadInt16();
            gridWidth = reader.ReadUInt16();
            gridHeight = reader.ReadUInt16();
            AsepriteUtilities.SkipBytes(reader, 84);
            return true;
        }

        internal void AddFrame(FrameData frame)
        {
            m_FrameData.Add(frame);
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;
            for (int i = 0; i < m_FrameData.Count; i++)
                m_FrameData[i]?.Dispose();
        }
    }
}
#endif
