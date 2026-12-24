using System;
using System.IO;
using System.Security.Cryptography;

namespace UnityEditor.Build.Pipeline.Utilities
{
    internal sealed class HashStream : Stream
    {
        private readonly HashAlgorithm m_Algorithm;
        private long m_Position;

        public HashStream(HashAlgorithm algorithm)
        {
            m_Algorithm = algorithm ?? throw new ArgumentNullException(nameof(algorithm));
        }

        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => m_Position;
        public override long Position
        {
            get => m_Position;
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count)
        {
            if (buffer == null)
                throw new ArgumentNullException(nameof(buffer));
            m_Algorithm.TransformBlock(buffer, offset, count, buffer, offset);
            m_Position += count;
        }
    }
}
