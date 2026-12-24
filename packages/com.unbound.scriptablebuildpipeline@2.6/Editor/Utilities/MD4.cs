using System;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace UnityEditor.Build.Pipeline.Utilities
{
    public sealed class MD4 : HashAlgorithm
    {
        private uint m_A;
        private uint m_B;
        private uint m_C;
        private uint m_D;
        private readonly byte[] m_Buffer = new byte[64];
        private int m_BufferCount;
        private long m_TotalBytes;

        internal MD4()
        {
            HashSizeValue = 128;
            Initialize();
        }

        public static new MD4 Create()
        {
            return new MD4();
        }

        public override void Initialize()
        {
            m_A = 0x67452301u;
            m_B = 0xEFCDAB89u;
            m_C = 0x98BADCFEu;
            m_D = 0x10325476u;
            m_BufferCount = 0;
            m_TotalBytes = 0;
            Array.Clear(m_Buffer, 0, m_Buffer.Length);
        }

        protected override void HashCore(byte[] array, int ibStart, int cbSize)
        {
            if (array == null || cbSize <= 0)
                return;

            m_TotalBytes += cbSize;
            int offset = ibStart;
            int remaining = cbSize;

            if (m_BufferCount > 0)
            {
                int toCopy = Math.Min(64 - m_BufferCount, remaining);
                Buffer.BlockCopy(array, offset, m_Buffer, m_BufferCount, toCopy);
                m_BufferCount += toCopy;
                offset += toCopy;
                remaining -= toCopy;

                if (m_BufferCount == 64)
                {
                    ProcessBlock(m_Buffer, 0);
                    m_BufferCount = 0;
                }
            }

            while (remaining >= 64)
            {
                ProcessBlock(array, offset);
                offset += 64;
                remaining -= 64;
            }

            if (remaining > 0)
            {
                Buffer.BlockCopy(array, offset, m_Buffer, 0, remaining);
                m_BufferCount = remaining;
            }
        }

        protected override byte[] HashFinal()
        {
            ulong bitLength = (ulong)m_TotalBytes * 8UL;
            int padLen = m_BufferCount < 56 ? (56 - m_BufferCount) : (120 - m_BufferCount);

            byte[] padding = new byte[padLen + 8];
            padding[0] = 0x80;
            BinaryPrimitives.WriteUInt64LittleEndian(padding.AsSpan(padLen, 8), bitLength);

            HashCore(padding, 0, padding.Length);

            byte[] digest = new byte[16];
            BinaryPrimitives.WriteUInt32LittleEndian(digest.AsSpan(0, 4), m_A);
            BinaryPrimitives.WriteUInt32LittleEndian(digest.AsSpan(4, 4), m_B);
            BinaryPrimitives.WriteUInt32LittleEndian(digest.AsSpan(8, 4), m_C);
            BinaryPrimitives.WriteUInt32LittleEndian(digest.AsSpan(12, 4), m_D);
            return digest;
        }

        private void ProcessBlock(byte[] block, int offset)
        {
            Span<uint> x = stackalloc uint[16];
            var slice = block.AsSpan(offset, 64);
            for (int i = 0; i < 16; i++)
                x[i] = BinaryPrimitives.ReadUInt32LittleEndian(slice.Slice(i * 4, 4));

            uint a = m_A;
            uint b = m_B;
            uint c = m_C;
            uint d = m_D;

            // Round 1
            a = Round1(a, b, c, d, x[0], 3);  d = Round1(d, a, b, c, x[1], 7);  c = Round1(c, d, a, b, x[2], 11);  b = Round1(b, c, d, a, x[3], 19);
            a = Round1(a, b, c, d, x[4], 3);  d = Round1(d, a, b, c, x[5], 7);  c = Round1(c, d, a, b, x[6], 11);  b = Round1(b, c, d, a, x[7], 19);
            a = Round1(a, b, c, d, x[8], 3);  d = Round1(d, a, b, c, x[9], 7);  c = Round1(c, d, a, b, x[10], 11); b = Round1(b, c, d, a, x[11], 19);
            a = Round1(a, b, c, d, x[12], 3); d = Round1(d, a, b, c, x[13], 7); c = Round1(c, d, a, b, x[14], 11); b = Round1(b, c, d, a, x[15], 19);

            // Round 2
            a = Round2(a, b, c, d, x[0], 3);  d = Round2(d, a, b, c, x[4], 5);  c = Round2(c, d, a, b, x[8], 9);   b = Round2(b, c, d, a, x[12], 13);
            a = Round2(a, b, c, d, x[1], 3);  d = Round2(d, a, b, c, x[5], 5);  c = Round2(c, d, a, b, x[9], 9);   b = Round2(b, c, d, a, x[13], 13);
            a = Round2(a, b, c, d, x[2], 3);  d = Round2(d, a, b, c, x[6], 5);  c = Round2(c, d, a, b, x[10], 9);  b = Round2(b, c, d, a, x[14], 13);
            a = Round2(a, b, c, d, x[3], 3);  d = Round2(d, a, b, c, x[7], 5);  c = Round2(c, d, a, b, x[11], 9);  b = Round2(b, c, d, a, x[15], 13);

            // Round 3
            a = Round3(a, b, c, d, x[0], 3);  d = Round3(d, a, b, c, x[8], 9);  c = Round3(c, d, a, b, x[4], 11);  b = Round3(b, c, d, a, x[12], 15);
            a = Round3(a, b, c, d, x[2], 3);  d = Round3(d, a, b, c, x[10], 9); c = Round3(c, d, a, b, x[6], 11);  b = Round3(b, c, d, a, x[14], 15);
            a = Round3(a, b, c, d, x[1], 3);  d = Round3(d, a, b, c, x[9], 9);  c = Round3(c, d, a, b, x[5], 11);  b = Round3(b, c, d, a, x[13], 15);
            a = Round3(a, b, c, d, x[3], 3);  d = Round3(d, a, b, c, x[11], 9); c = Round3(c, d, a, b, x[7], 11);  b = Round3(b, c, d, a, x[15], 15);

            unchecked
            {
                m_A += a;
                m_B += b;
                m_C += c;
                m_D += d;
            }
        }

        private static uint RotL(uint x, int n) => (x << n) | (x >> (32 - n));

        private static uint Round1(uint a, uint b, uint c, uint d, uint x, int s) =>
            RotL(unchecked(a + ((b & c) | (~b & d)) + x), s);

        private static uint Round2(uint a, uint b, uint c, uint d, uint x, int s) =>
            RotL(unchecked(a + ((b & c) | (b & d) | (c & d)) + x + 0x5A827999u), s);

        private static uint Round3(uint a, uint b, uint c, uint d, uint x, int s) =>
            RotL(unchecked(a + (b ^ c ^ d) + x + 0x6ED9EBA1u), s);
    }
}
