#if UNITY_EDITOR
using System;
using System.Collections.ObjectModel;
using System.IO;

namespace UnityEditor.U2D.Aseprite
{
    public enum LoopAnimationDirection
    {
        Forward = 0,
        Reverse = 1,
        PingPong = 2,
        PingPongReverse = 3
    }

    public class TagData
    {
        public ushort fromFrame { get; set; }
        public ushort toFrame { get; set; }
        public LoopAnimationDirection loopDirection { get; set; }
        public ushort noOfRepeats { get; set; }
        public string name { get; set; }

        public TagData()
        {
        }
    }

    public class TagsChunk : BaseChunk
    {
        private TagData[] m_TagData = Array.Empty<TagData>();
        private ReadOnlyCollection<TagData> m_TagDataReadOnly;

        public override ChunkTypes chunkType => ChunkTypes.Tags;

        public int noOfTags { get; private set; }

        public ReadOnlyCollection<TagData> tagData =>
            m_TagDataReadOnly ?? (m_TagDataReadOnly = new ReadOnlyCollection<TagData>(m_TagData));

        internal TagsChunk(uint chunkSize) : base(chunkSize)
        {
        }

        protected override void InternalRead(BinaryReader reader)
        {
            ushort count = reader.ReadUInt16();
            noOfTags = count;
            AsepriteUtilities.SkipBytes(reader, 8);

            var tags = new TagData[count];
            for (int i = 0; i < count; i++)
            {
                ushort fromFrame = reader.ReadUInt16();
                ushort toFrame = reader.ReadUInt16();
                var loopDir = (LoopAnimationDirection)reader.ReadByte();
                ushort repeats = reader.ReadUInt16();
                AsepriteUtilities.SkipBytes(reader, 6);
                // 3 deprecated tag RGB bytes + 1 extra byte
                AsepriteUtilities.SkipBytes(reader, 4);
                string tagName = AsepriteUtilities.ReadString(reader);

                tags[i] = new TagData
                {
                    fromFrame = fromFrame,
                    toFrame = toFrame,
                    loopDirection = loopDir,
                    noOfRepeats = repeats,
                    name = tagName
                };
            }

            m_TagData = tags;
            m_TagDataReadOnly = new ReadOnlyCollection<TagData>(m_TagData);
        }
    }
}
#endif
