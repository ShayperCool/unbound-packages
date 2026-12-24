#if UNITY_EDITOR
using System.IO;

namespace UnityEditor.U2D.Aseprite
{
    internal class SliceChunk : BaseChunk
    {
        public override ChunkTypes chunkType => ChunkTypes.Slice;

        internal SliceChunk(uint chunkSize) : base(chunkSize)
        {
        }

        protected override void InternalRead(BinaryReader reader)
        {
        }
    }
}
#endif
