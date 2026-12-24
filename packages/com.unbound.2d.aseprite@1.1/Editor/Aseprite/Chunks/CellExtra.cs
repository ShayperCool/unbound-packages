#if UNITY_EDITOR
using System.IO;

namespace UnityEditor.U2D.Aseprite
{
    internal class CellExtra : BaseChunk
    {
        public override ChunkTypes chunkType => ChunkTypes.CellExtra;

        internal CellExtra(uint chunkSize) : base(chunkSize)
        {
        }

        protected override void InternalRead(BinaryReader reader)
        {
        }
    }
}
#endif
