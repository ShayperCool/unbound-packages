#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    internal class OldPaletteChunk : BaseChunk, IPaletteProvider
    {
        private Color32[] m_Colors = Array.Empty<Color32>();
        private bool[] m_Present = Array.Empty<bool>();

        public override ChunkTypes chunkType => ChunkTypes.OldPalette;

        internal OldPaletteChunk(uint chunkSize) : base(chunkSize)
        {
        }

        protected override void InternalRead(BinaryReader reader)
        {
            ushort packetCount = reader.ReadUInt16();
            var colors = new Color32[256];
            var present = new bool[256];
            int colorIndex = 0;

            for (int p = 0; p < packetCount; p++)
            {
                byte skip = reader.ReadByte();
                colorIndex += skip;
                byte rawCount = reader.ReadByte();
                int count = rawCount == 0 ? 256 : rawCount;

                for (int i = 0; i < count; i++)
                {
                    byte r = reader.ReadByte();
                    byte g = reader.ReadByte();
                    byte b = reader.ReadByte();
                    if (colorIndex >= 0 && colorIndex < 256)
                    {
                        colors[colorIndex] = new Color32(r, g, b, 255);
                        present[colorIndex] = true;
                    }
                    colorIndex++;
                }
            }

            m_Colors = colors;
            m_Present = present;
        }

        bool IPaletteProvider.TryGetColor(int index, out Color32 color)
        {
            if (index >= 0 && index < m_Colors.Length && m_Present[index])
            {
                color = m_Colors[index];
                return true;
            }
            color = default;
            return false;
        }
    }
}
#endif
