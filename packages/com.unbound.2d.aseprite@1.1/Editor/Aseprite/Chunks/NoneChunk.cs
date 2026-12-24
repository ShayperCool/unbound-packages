#if UNITY_EDITOR
using System.IO;

namespace UnityEditor.U2D.Aseprite
{
    internal class NoneChunk : BaseChunk
    {
        public override ChunkTypes chunkType => ChunkTypes.None;

        internal NoneChunk(uint chunkSize) : base(chunkSize)
        {
        }

        protected override void InternalRead(BinaryReader reader)
        {
        }
    }
}
#endif
