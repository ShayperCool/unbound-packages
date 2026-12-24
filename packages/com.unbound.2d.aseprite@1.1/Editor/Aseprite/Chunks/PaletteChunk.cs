#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    public struct PaletteEntry
    {
        private readonly Color32 m_Color;
        private readonly string m_Name;

        public readonly Color32 color => m_Color;
        public readonly string name => m_Name;

        internal PaletteEntry(Color32 color, string name)
        {
            m_Color = color;
            m_Name = name ?? string.Empty;
        }
    }

    public class PaletteChunk : BaseChunk, IPaletteProvider
    {
        private PaletteEntry[] m_Entries = Array.Empty<PaletteEntry>();
        private ReadOnlyCollection<PaletteEntry> m_EntriesReadOnly;

        public override ChunkTypes chunkType => ChunkTypes.Palette;

        public uint noOfEntries { get; private set; }
        public uint firstColorIndex { get; private set; }
        public uint lastColorIndex { get; private set; }

        public ReadOnlyCollection<PaletteEntry> entries =>
            m_EntriesReadOnly ?? (m_EntriesReadOnly = new ReadOnlyCollection<PaletteEntry>(m_Entries));

        internal PaletteChunk(uint chunkSize) : base(chunkSize)
        {
        }

        protected override void InternalRead(BinaryReader reader)
        {
            noOfEntries = reader.ReadUInt32();
            firstColorIndex = reader.ReadUInt32();
            lastColorIndex = reader.ReadUInt32();
            AsepriteUtilities.SkipBytes(reader, 8);

            if (lastColorIndex < firstColorIndex)
            {
                m_Entries = Array.Empty<PaletteEntry>();
                m_EntriesReadOnly = null;
                return;
            }

            uint count = lastColorIndex - firstColorIndex + 1;
            if (count > 65536)
                throw new InvalidDataException($"Palette entry count {count} exceeds reasonable bounds.");

            var list = new PaletteEntry[count];
            for (uint i = 0; i < count; i++)
            {
                ushort entryFlags = reader.ReadUInt16();
                byte r = reader.ReadByte();
                byte g = reader.ReadByte();
                byte b = reader.ReadByte();
                byte a = reader.ReadByte();
                string entryName = (entryFlags & 1) != 0 ? AsepriteUtilities.ReadString(reader) : string.Empty;
                list[i] = new PaletteEntry(new Color32(r, g, b, a), entryName);
            }

            m_Entries = list;
            m_EntriesReadOnly = new ReadOnlyCollection<PaletteEntry>(m_Entries);
        }

        bool IPaletteProvider.TryGetColor(int index, out Color32 color)
        {
            if (index >= 0 && (uint)index >= firstColorIndex && (uint)index <= lastColorIndex)
            {
                int offset = (int)((uint)index - firstColorIndex);
                if (offset >= 0 && offset < m_Entries.Length)
                {
                    color = m_Entries[offset].color;
                    return true;
                }
            }
            color = default;
            return false;
        }
    }
}
#endif
