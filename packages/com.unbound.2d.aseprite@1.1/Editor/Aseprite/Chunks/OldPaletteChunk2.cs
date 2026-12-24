#if UNITY_EDITOR
using System.IO;

namespace UnityEditor.U2D.Aseprite
{
    internal class OldPaletteChunk2 : BaseChunk
    {
        public override ChunkTypes chunkType => ChunkTypes.OldPalette2;

        internal OldPaletteChunk2(uint chunkSize) : base(chunkSize)
        {
        }

        protected override void InternalRead(BinaryReader reader)
        {
            // Legacy 6-bit palette chunk; cleanly skipped per specification
        }
    }
}
#endif
