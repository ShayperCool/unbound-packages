#if UNITY_EDITOR
using System.IO;

namespace UnityEditor.U2D.Aseprite
{
    internal class MaskChunk : BaseChunk
    {
        public override ChunkTypes chunkType => ChunkTypes.Mask;

        internal MaskChunk(uint chunkSize) : base(chunkSize)
        {
        }

        protected override void InternalRead(BinaryReader reader)
        {
        }
    }
}
#endif
