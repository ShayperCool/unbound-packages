#if UNITY_EDITOR
using System.IO;

namespace UnityEditor.U2D.Aseprite
{
    internal class PathChunk : BaseChunk
    {
        public override ChunkTypes chunkType => ChunkTypes.Path;

        internal PathChunk(uint chunkSize) : base(chunkSize)
        {
        }

        protected override void InternalRead(BinaryReader reader)
        {
        }
    }
}
#endif
