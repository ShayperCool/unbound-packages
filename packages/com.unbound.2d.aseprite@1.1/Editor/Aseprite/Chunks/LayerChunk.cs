#if UNITY_EDITOR
using System;
using System.IO;

namespace UnityEditor.U2D.Aseprite
{
    [Flags]
    public enum LayerFlags
    {
        Visible = 1,
        Editable = 2,
        LockMovement = 4,
        Background = 8,
        PreferLinkedCels = 16,
        DisplayAsCollapsed = 32,
        ReferenceLayer = 64
    }

    public enum LayerTypes
    {
        Normal = 0,
        Group = 1,
        Tilemap = 2
    }

    public enum BlendModes
    {
        Normal = 0,
        Multiply = 1,
        Screen = 2,
        Overlay = 3,
        Darken = 4,
        Lighten = 5,
        ColorDodge = 6,
        ColorBurn = 7,
        HardLight = 8,
        SoftLight = 9,
        Difference = 10,
        Exclusion = 11,
        Hue = 12,
        Saturation = 13,
        Color = 14,
        Luminosity = 15,
        Addition = 16,
        Subtract = 17,
        Divide = 18
    }

    public class LayerChunk : BaseChunk
    {
        private readonly bool m_HasUuidFlag;

        public override ChunkTypes chunkType => ChunkTypes.Layer;

        public LayerFlags flags { get; private set; }
        public LayerTypes layerType { get; private set; }
        public ushort childLevel { get; private set; }
        public BlendModes blendMode { get; private set; }
        public byte opacity { get; private set; }
        public string name { get; private set; }
        public uint tileSetIndex { get; private set; }

        internal UUID uuid { get; private set; }
        internal bool hasUuid { get; private set; }

        internal LayerChunk(uint chunkSize, bool hasUuidFlag) : base(chunkSize)
        {
            m_HasUuidFlag = hasUuidFlag;
        }

        protected override void InternalRead(BinaryReader reader)
        {
            flags = (LayerFlags)reader.ReadUInt16();
            layerType = (LayerTypes)reader.ReadUInt16();
            childLevel = reader.ReadUInt16();
            // Default layer width & height (ignored per Aseprite spec)
            reader.ReadUInt16();
            reader.ReadUInt16();
            blendMode = (BlendModes)reader.ReadUInt16();
            opacity = reader.ReadByte();
            AsepriteUtilities.SkipBytes(reader, 3);
            name = AsepriteUtilities.ReadString(reader);

            if (layerType == LayerTypes.Tilemap)
                tileSetIndex = reader.ReadUInt32();

            if (m_HasUuidFlag && reader.BaseStream.Position + 16 <= reader.BaseStream.Length)
            {
                uint v0 = reader.ReadUInt32();
                uint v1 = reader.ReadUInt32();
                uint v2 = reader.ReadUInt32();
                uint v3 = reader.ReadUInt32();
                uuid = new UUID(v0, v1, v2, v3);
                hasUuid = true;
            }
        }
    }
}
#endif
