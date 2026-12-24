#if UNITY_EDITOR
using System.IO;

namespace UnityEditor.U2D.Aseprite
{
    public enum ColorProfileTypes
    {
        NoProfile = 0,
        sRGB = 1,
        ICC = 2
    }

    public class ColorProfileChunk : BaseChunk
    {
        public override ChunkTypes chunkType => ChunkTypes.ColorProfile;

        public ColorProfileTypes profileType { get; private set; }
        public ushort flags { get; private set; }
        public float gamma { get; private set; }

        internal byte[] iccProfileData { get; private set; }

        internal ColorProfileChunk(uint chunkSize) : base(chunkSize)
        {
        }

        protected override void InternalRead(BinaryReader reader)
        {
            profileType = (ColorProfileTypes)reader.ReadUInt16();
            flags = reader.ReadUInt16();
            gamma = reader.ReadSingle();
            AsepriteUtilities.SkipBytes(reader, 8);

            if (profileType == ColorProfileTypes.ICC && reader.BaseStream.Position + 4 <= reader.BaseStream.Length)
            {
                uint iccLen = reader.ReadUInt32();
                if (iccLen > 0 && reader.BaseStream.Position + iccLen <= reader.BaseStream.Length)
                    iccProfileData = reader.ReadBytes((int)iccLen);
            }
        }
    }
}
#endif
