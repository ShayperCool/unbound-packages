#if UNITY_EDITOR
using System.IO;

namespace UnityEditor.U2D.Aseprite
{
    internal class ExternalFilesChunk : BaseChunk
    {
        public override ChunkTypes chunkType => ChunkTypes.ExternalFiles;

        internal ExternalFilesChunk(uint chunkSize) : base(chunkSize)
        {
        }

        protected override void InternalRead(BinaryReader reader)
        {
        }
    }
}
#endif
