#if UNITY_EDITOR
using System;
using System.Buffers;
using System.IO;

namespace UnityEditor.U2D.Aseprite
{
    [Flags]
    public enum TileSetFlags
    {
        IncludesLinkToExternal = 1,
        IncludesTilesInFile = 2,
        Misc = 4
    }

    public class TilesetChunk : BaseChunk
    {
        public override ChunkTypes chunkType => ChunkTypes.Tileset;

        public uint tileSetId { get; private set; }
        public TileSetFlags tileSetFlags { get; private set; }
        public uint noOfTiles { get; private set; }
        public ushort width { get; private set; }
        public ushort height { get; private set; }
        public string tileSetName { get; private set; }

        internal short baseIndex { get; private set; }

        internal TilesetChunk(uint chunkSize) : base(chunkSize)
        {
        }

        protected override void InternalRead(BinaryReader reader)
        {
            tileSetId = reader.ReadUInt32();
            tileSetFlags = (TileSetFlags)reader.ReadUInt32();
            noOfTiles = reader.ReadUInt32();
            width = reader.ReadUInt16();
            height = reader.ReadUInt16();
            baseIndex = reader.ReadInt16();
            AsepriteUtilities.SkipBytes(reader, 14);
            tileSetName = AsepriteUtilities.ReadString(reader);

            if ((tileSetFlags & TileSetFlags.IncludesLinkToExternal) != 0)
            {
                reader.ReadUInt32(); // external file id
                reader.ReadUInt32(); // tileset id in external file
            }

            if ((tileSetFlags & TileSetFlags.IncludesTilesInFile) != 0 &&
                reader.BaseStream.Position + 4 <= reader.BaseStream.Length)
            {
                uint compressedLength = reader.ReadUInt32();
                int remaining = (int)Math.Min(compressedLength, reader.BaseStream.Length - reader.BaseStream.Position);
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
        }
    }
}
#endif
