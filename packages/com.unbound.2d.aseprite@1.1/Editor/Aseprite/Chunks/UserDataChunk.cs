#if UNITY_EDITOR
using System.IO;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    public class UserDataChunk : BaseChunk
    {
        public override ChunkTypes chunkType => ChunkTypes.UserData;

        public string text { get; private set; }
        public Color32 color { get; private set; }

        internal UserDataChunk(uint chunkSize) : base(chunkSize)
        {
        }

        protected override void InternalRead(BinaryReader reader)
        {
            uint flags = reader.ReadUInt32();
            if ((flags & 1u) != 0)
                text = AsepriteUtilities.ReadString(reader);
            if ((flags & 2u) != 0)
            {
                byte r = reader.ReadByte();
                byte g = reader.ReadByte();
                byte b = reader.ReadByte();
                byte a = reader.ReadByte();
                color = new Color32(r, g, b, a);
            }
        }
    }
}
#endif
