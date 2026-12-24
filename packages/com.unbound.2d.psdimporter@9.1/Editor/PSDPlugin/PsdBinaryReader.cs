#if UNITY_EDITOR
using System;
using System.Buffers;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace PhotoshopFile
{
    /// <summary>
    /// High-performance big-endian binary reader for Adobe PSD (v1) and PSB (v2) streams.
    /// Supports a zero-virtual-call byte[] fast path (typical files) and a Stream fallback (huge files).
    /// Does not own or close the underlying stream.
    /// </summary>
    internal sealed class PsdBinaryReader
    {
        private readonly Stream m_Stream;
        private readonly byte[] m_Buffer;
        private readonly int m_BufferLength;
        private int m_BufferPos;
        private readonly byte[] m_Scratch = new byte[16];

        public PsdBinaryReader(Stream stream)
        {
            m_Stream = stream ?? throw new ArgumentNullException(nameof(stream));
        }

        public PsdBinaryReader(byte[] buffer, int length)
        {
            m_Buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
            m_BufferLength = length;
            m_BufferPos = 0;
        }

        public bool HasMemoryBuffer => m_Buffer != null;

        public long Position
        {
            get => m_Buffer != null ? m_BufferPos : m_Stream.Position;
            set
            {
                if (m_Buffer != null)
                {
                    if (value < 0 || value > m_BufferLength)
                        throw new PsdInvalidException($"Seek position {value} out of PSD buffer bounds [0..{m_BufferLength}].");
                    m_BufferPos = (int)value;
                }
                else
                {
                    m_Stream.Position = value;
                }
            }
        }

        public long Length => m_Buffer != null ? m_BufferLength : m_Stream.Length;

        public ReadOnlySpan<byte> SliceAt(long offset, int count)
        {
            if (m_Buffer == null)
                throw new InvalidOperationException("SliceAt requires a memory buffer.");
            if (offset < 0 || count < 0 || offset > m_BufferLength || count > m_BufferLength - offset)
                throw new PsdInvalidException($"Slice [{offset}..{offset}+{count}] exceeds PSD buffer length {m_BufferLength}.");
            return new ReadOnlySpan<byte>(m_Buffer, (int)offset, count);
        }

        public byte[] RawBuffer => m_Buffer;

        public void ReadExactly(byte[] buffer, int offset, int count)
        {
            if (count <= 0)
                return;
            if (m_Buffer != null)
            {
                if (count > m_BufferLength - m_BufferPos)
                    throw new PsdInvalidException($"Unexpected end of PSD buffer (needed {count} bytes, available {m_BufferLength - m_BufferPos}).");
                Buffer.BlockCopy(m_Buffer, m_BufferPos, buffer, offset, count);
                m_BufferPos += count;
                return;
            }
            int readTotal = 0;
            while (readTotal < count)
            {
                int n = m_Stream.Read(buffer, offset + readTotal, count - readTotal);
                if (n <= 0)
                    throw new PsdInvalidException($"Unexpected end of PSD stream (needed {count} bytes, got {readTotal}).");
                readTotal += n;
            }
        }

        public void ReadExactly(Span<byte> dest)
        {
            if (m_Buffer != null)
            {
                if (dest.Length > m_BufferLength - m_BufferPos)
                    throw new PsdInvalidException($"Unexpected end of PSD buffer (needed {dest.Length} bytes).");
                new ReadOnlySpan<byte>(m_Buffer, m_BufferPos, dest.Length).CopyTo(dest);
                m_BufferPos += dest.Length;
                return;
            }
            int readTotal = 0;
            while (readTotal < dest.Length)
            {
                int n = m_Stream.Read(dest.Slice(readTotal));
                if (n <= 0)
                    throw new PsdInvalidException($"Unexpected end of PSD stream (needed {dest.Length} bytes, got {readTotal}).");
                readTotal += n;
            }
        }

        public byte ReadByte()
        {
            if (m_Buffer != null)
            {
                if (m_BufferPos >= m_BufferLength)
                    throw new PsdInvalidException("Unexpected end of PSD buffer while reading byte.");
                return m_Buffer[m_BufferPos++];
            }
            int b = m_Stream.ReadByte();
            if (b < 0)
                throw new PsdInvalidException("Unexpected end of PSD stream while reading byte.");
            return (byte)b;
        }

        public short ReadInt16()
        {
            if (m_Buffer != null)
            {
                if (m_BufferPos + 2 > m_BufferLength)
                    throw new PsdInvalidException("Unexpected end of PSD buffer.");
                short v = BinaryPrimitives.ReadInt16BigEndian(new ReadOnlySpan<byte>(m_Buffer, m_BufferPos, 2));
                m_BufferPos += 2;
                return v;
            }
            ReadExactly(m_Scratch.AsSpan(0, 2));
            return BinaryPrimitives.ReadInt16BigEndian(m_Scratch);
        }

        public ushort ReadUInt16()
        {
            if (m_Buffer != null)
            {
                if (m_BufferPos + 2 > m_BufferLength)
                    throw new PsdInvalidException("Unexpected end of PSD buffer.");
                ushort v = BinaryPrimitives.ReadUInt16BigEndian(new ReadOnlySpan<byte>(m_Buffer, m_BufferPos, 2));
                m_BufferPos += 2;
                return v;
            }
            ReadExactly(m_Scratch.AsSpan(0, 2));
            return BinaryPrimitives.ReadUInt16BigEndian(m_Scratch);
        }

        public int ReadInt32()
        {
            if (m_Buffer != null)
            {
                if (m_BufferPos + 4 > m_BufferLength)
                    throw new PsdInvalidException("Unexpected end of PSD buffer.");
                int v = BinaryPrimitives.ReadInt32BigEndian(new ReadOnlySpan<byte>(m_Buffer, m_BufferPos, 4));
                m_BufferPos += 4;
                return v;
            }
            ReadExactly(m_Scratch.AsSpan(0, 4));
            return BinaryPrimitives.ReadInt32BigEndian(m_Scratch);
        }

        public uint ReadUInt32()
        {
            if (m_Buffer != null)
            {
                if (m_BufferPos + 4 > m_BufferLength)
                    throw new PsdInvalidException("Unexpected end of PSD buffer.");
                uint v = BinaryPrimitives.ReadUInt32BigEndian(new ReadOnlySpan<byte>(m_Buffer, m_BufferPos, 4));
                m_BufferPos += 4;
                return v;
            }
            ReadExactly(m_Scratch.AsSpan(0, 4));
            return BinaryPrimitives.ReadUInt32BigEndian(m_Scratch);
        }

        public long ReadInt64()
        {
            if (m_Buffer != null)
            {
                if (m_BufferPos + 8 > m_BufferLength)
                    throw new PsdInvalidException("Unexpected end of PSD buffer.");
                long v = BinaryPrimitives.ReadInt64BigEndian(new ReadOnlySpan<byte>(m_Buffer, m_BufferPos, 8));
                m_BufferPos += 8;
                return v;
            }
            ReadExactly(m_Scratch.AsSpan(0, 8));
            return BinaryPrimitives.ReadInt64BigEndian(m_Scratch);
        }

        public long ReadLength(bool isPsb)
        {
            return isPsb ? ReadInt64() : ReadUInt32();
        }

        public uint ReadTagUInt32()
        {
            return ReadUInt32();
        }

        public string ReadPascalString(int padMultiple)
        {
            int len = ReadByte();
            string result = string.Empty;
            if (len > 0)
            {
                char[] chars = ArrayPool<char>.Shared.Rent(len);
                try
                {
                    if (m_Buffer != null)
                    {
                        if (len > m_BufferLength - m_BufferPos)
                            throw new PsdInvalidException("Unexpected end of PSD buffer while reading Pascal string.");
                        for (int i = 0; i < len; i++)
                            chars[i] = (char)m_Buffer[m_BufferPos + i];
                        m_BufferPos += len;
                    }
                    else
                    {
                        byte[] rented = ArrayPool<byte>.Shared.Rent(len);
                        try
                        {
                            ReadExactly(rented, 0, len);
                            for (int i = 0; i < len; i++)
                                chars[i] = (char)rented[i];
                        }
                        finally
                        {
                            ArrayPool<byte>.Shared.Return(rented);
                        }
                    }
                    result = new string(chars, 0, len);
                }
                finally
                {
                    ArrayPool<char>.Shared.Return(chars);
                }
            }

            if (padMultiple > 1)
            {
                int total = 1 + len;
                int rem = total % padMultiple;
                if (rem != 0)
                    Skip(padMultiple - rem);
            }
            return result;
        }

        public string ReadUnicodeString()
        {
            uint charCount = ReadUInt32();
            if (charCount == 0)
                return string.Empty;
            if (charCount > 1024 * 1024)
                throw new PsdInvalidException($"Invalid UTF-16BE string length: {charCount}.");

            int byteCount = (int)(charCount * 2);
            if (m_Buffer != null)
            {
                if (byteCount > m_BufferLength - m_BufferPos)
                    throw new PsdInvalidException("Unexpected end of PSD buffer while reading Unicode string.");
                string s = Encoding.BigEndianUnicode.GetString(m_Buffer, m_BufferPos, byteCount);
                m_BufferPos += byteCount;
                return s.Length > 0 && s[s.Length - 1] == '\0' ? s.TrimEnd('\0') : s;
            }

            byte[] rented = ArrayPool<byte>.Shared.Rent(byteCount);
            try
            {
                ReadExactly(rented, 0, byteCount);
                string s = Encoding.BigEndianUnicode.GetString(rented, 0, byteCount);
                return s.Length > 0 && s[s.Length - 1] == '\0' ? s.TrimEnd('\0') : s;
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(rented);
            }
        }

        public void Skip(long byteCount)
        {
            if (byteCount < 0)
                throw new PsdInvalidException($"Negative skip length: {byteCount}.");
            if (byteCount == 0)
                return;
            long remaining = Length - Position;
            if (byteCount > remaining)
                throw new PsdInvalidException($"Attempted to skip past end of PSD stream ({byteCount} > {remaining} remaining).");
            Position = Position + byteCount;
        }
    }

    /// <summary>
    /// O(W * H) PSD/PSB planar channel decompressors (Raw, RLE PackBits, ZIP, ZIP with horizontal differencing).
    /// Uses ArrayPool scratch buffers and zero-copy spans to eliminate per-scanline or per-pixel GC allocations.
    /// </summary>
    internal static class PsdChannelDecompressor
    {
        public static void DecompressChannel(
            PsdBinaryReader reader,
            long dataStartOffset,
            long totalChannelBytes,
            int width,
            int height,
            int bitDepth,
            bool isPsb,
            byte[] destBuffer)
        {
            if (width <= 0 || height <= 0 || totalChannelBytes < 2)
                return;

            reader.Position = dataStartOffset;
            var compression = (ImageCompression)reader.ReadUInt16();
            long payloadBytes = totalChannelBytes - 2;
            int rowBytes = GetRowByteCount(width, bitDepth);
            int expectedTotal = checked(rowBytes * height);

            switch (compression)
            {
                case ImageCompression.Raw:
                {
                    int toRead = (int)Math.Min(payloadBytes, expectedTotal);
                    reader.ReadExactly(destBuffer, 0, toRead);
                    if (toRead < expectedTotal)
                        Array.Clear(destBuffer, toRead, expectedTotal - toRead);
                    break;
                }
                case ImageCompression.Rle:
                {
                    DecompressRle(reader, height, rowBytes, isPsb, destBuffer);
                    break;
                }
                case ImageCompression.Zip:
                {
                    DecompressZip(reader, payloadBytes, destBuffer, expectedTotal);
                    break;
                }
                case ImageCompression.ZipPrediction:
                {
                    DecompressZip(reader, payloadBytes, destBuffer, expectedTotal);
                    UndoHorizontalPrediction(destBuffer, width, height, bitDepth, rowBytes);
                    break;
                }
                default:
                    throw new PsdInvalidException($"Unsupported PSD channel compression mode: {(int)compression}.");
            }
        }

        public static void DecompressMergedChannels(
            PsdBinaryReader reader,
            int channelCount,
            int width,
            int height,
            int bitDepth,
            bool isPsb,
            byte[][] channelBuffers)
        {
            if (width <= 0 || height <= 0 || channelCount <= 0)
                return;

            var compression = (ImageCompression)reader.ReadUInt16();
            int rowBytes = GetRowByteCount(width, bitDepth);
            int planeBytes = checked(rowBytes * height);

            switch (compression)
            {
                case ImageCompression.Raw:
                {
                    for (int c = 0; c < channelCount; c++)
                    {
                        if (c < channelBuffers.Length && channelBuffers[c] != null)
                            reader.ReadExactly(channelBuffers[c], 0, planeBytes);
                        else
                            reader.Skip(planeBytes);
                    }
                    break;
                }
                case ImageCompression.Rle:
                {
                    int totalRows = checked(channelCount * height);
                    int[] rowLengths = ArrayPool<int>.Shared.Rent(totalRows);
                    try
                    {
                        int maxRowLen = 0;
                        for (int r = 0; r < totalRows; r++)
                        {
                            long rawLen = isPsb ? (long)reader.ReadUInt32() : reader.ReadUInt16();
                            if (rawLen > int.MaxValue)
                                throw new RleException($"RLE row byte length exceeds Int32 ({rawLen}) at row {r}.");
                            int rl = (int)rawLen;
                            rowLengths[r] = rl;
                            if (rl > maxRowLen)
                                maxRowLen = rl;
                        }

                        if (reader.HasMemoryBuffer)
                        {
                            for (int c = 0; c < channelCount; c++)
                            {
                                byte[] dst = c < channelBuffers.Length ? channelBuffers[c] : null;
                                for (int y = 0; y < height; y++)
                                {
                                    int compLen = rowLengths[c * height + y];
                                    if (compLen <= 0)
                                    {
                                        if (dst != null)
                                            Array.Clear(dst, y * rowBytes, rowBytes);
                                        continue;
                                    }
                                    if (dst == null)
                                    {
                                        reader.Skip(compLen);
                                        continue;
                                    }
                                    ReadOnlySpan<byte> rowSpan = reader.SliceAt(reader.Position, compLen);
                                    reader.Skip(compLen);
                                    DecodePackBitsRow(rowSpan, dst.AsSpan(y * rowBytes, rowBytes));
                                }
                            }
                        }
                        else
                        {
                            byte[] rowScratch = ArrayPool<byte>.Shared.Rent(Math.Max(1, maxRowLen));
                            try
                            {
                                for (int c = 0; c < channelCount; c++)
                                {
                                    byte[] dst = c < channelBuffers.Length ? channelBuffers[c] : null;
                                    for (int y = 0; y < height; y++)
                                    {
                                        int compLen = rowLengths[c * height + y];
                                        if (compLen <= 0)
                                        {
                                            if (dst != null)
                                                Array.Clear(dst, y * rowBytes, rowBytes);
                                            continue;
                                        }
                                        if (dst == null)
                                        {
                                            reader.Skip(compLen);
                                            continue;
                                        }
                                        reader.ReadExactly(rowScratch, 0, compLen);
                                        DecodePackBitsRow(rowScratch.AsSpan(0, compLen), dst.AsSpan(y * rowBytes, rowBytes));
                                    }
                                }
                            }
                            finally
                            {
                                ArrayPool<byte>.Shared.Return(rowScratch);
                            }
                        }
                    }
                    finally
                    {
                        ArrayPool<int>.Shared.Return(rowLengths);
                    }
                    break;
                }
                case ImageCompression.Zip:
                case ImageCompression.ZipPrediction:
                {
                    long remaining = reader.Length - reader.Position;
                    int totalOut = checked(channelCount * planeBytes);
                    byte[] combined = ArrayPool<byte>.Shared.Rent(totalOut);
                    try
                    {
                        DecompressZip(reader, remaining, combined, totalOut);
                        for (int c = 0; c < channelCount; c++)
                        {
                            if (c < channelBuffers.Length && channelBuffers[c] != null)
                            {
                                Buffer.BlockCopy(combined, c * planeBytes, channelBuffers[c], 0, planeBytes);
                                if (compression == ImageCompression.ZipPrediction)
                                    UndoHorizontalPrediction(channelBuffers[c], width, height, bitDepth, rowBytes);
                            }
                        }
                    }
                    finally
                    {
                        ArrayPool<byte>.Shared.Return(combined);
                    }
                    break;
                }
                default:
                    throw new PsdInvalidException($"Unsupported PSD merged image compression mode: {(int)compression}.");
            }
        }

        public static int GetRowByteCount(int width, int bitDepth)
        {
            return bitDepth switch
            {
                1 => (width + 7) >> 3,
                8 => width,
                16 => checked(width * 2),
                32 => checked(width * 4),
                _ => throw new PsdInvalidException($"Unsupported PSD bit depth: {bitDepth}.")
            };
        }

        private static void DecompressRle(
            PsdBinaryReader reader,
            int height,
            int rowBytes,
            bool isPsb,
            byte[] destBuffer)
        {
            int[] rowLengths = ArrayPool<int>.Shared.Rent(height);
            try
            {
                int maxLen = 0;
                for (int y = 0; y < height; y++)
                {
                    int len = isPsb ? (int)reader.ReadUInt32() : reader.ReadUInt16();
                    if (len < 0)
                        throw new RleException($"Negative RLE row byte length ({len}) at row {y}.");
                    rowLengths[y] = len;
                    if (len > maxLen)
                        maxLen = len;
                }

                if (reader.HasMemoryBuffer)
                {
                    for (int y = 0; y < height; y++)
                    {
                        int compLen = rowLengths[y];
                        Span<byte> dstRow = destBuffer.AsSpan(y * rowBytes, rowBytes);
                        if (compLen == 0)
                        {
                            dstRow.Clear();
                            continue;
                        }
                        ReadOnlySpan<byte> rowSpan = reader.SliceAt(reader.Position, compLen);
                        reader.Skip(compLen);
                        DecodePackBitsRow(rowSpan, dstRow);
                    }
                }
                else
                {
                    byte[] rowScratch = ArrayPool<byte>.Shared.Rent(Math.Max(1, maxLen));
                    try
                    {
                        for (int y = 0; y < height; y++)
                        {
                            int compLen = rowLengths[y];
                            Span<byte> dstRow = destBuffer.AsSpan(y * rowBytes, rowBytes);
                            if (compLen == 0)
                            {
                                dstRow.Clear();
                                continue;
                            }
                            reader.ReadExactly(rowScratch, 0, compLen);
                            DecodePackBitsRow(rowScratch.AsSpan(0, compLen), dstRow);
                        }
                    }
                    finally
                    {
                        ArrayPool<byte>.Shared.Return(rowScratch);
                    }
                }
            }
            finally
            {
                ArrayPool<int>.Shared.Return(rowLengths);
            }
        }

        private static void DecodePackBitsRow(ReadOnlySpan<byte> src, Span<byte> dst)
        {
            int s = 0;
            int d = 0;
            int srcLen = src.Length;
            int dstLen = dst.Length;

            while (s < srcLen && d < dstLen)
            {
                sbyte header = (sbyte)src[s++];
                if (header >= 0)
                {
                    int count = header + 1;
                    if (count > srcLen - s)
                        throw new RleException("Truncated PackBits literal run.");
                    int copyCount = Math.Min(count, dstLen - d);
                    src.Slice(s, copyCount).CopyTo(dst.Slice(d, copyCount));
                    s += count;
                    d += copyCount;
                }
                else if (header != -128)
                {
                    int count = 1 - header;
                    if (s >= srcLen)
                        throw new RleException("Truncated PackBits repeat run.");
                    byte val = src[s++];
                    int fillCount = Math.Min(count, dstLen - d);
                    dst.Slice(d, fillCount).Fill(val);
                    d += fillCount;
                }
            }

            if (d < dstLen)
                dst.Slice(d).Clear();
        }

        private static void DecompressZip(PsdBinaryReader reader, long compressedLength, byte[] destBuffer, int expectedBytes)
        {
            if (compressedLength <= 2)
            {
                Array.Clear(destBuffer, 0, expectedBytes);
                return;
            }

            if (compressedLength > int.MaxValue)
                throw new PsdInvalidException($"Compressed ZIP channel length exceeds Int32: {compressedLength}.");
            int compInt = (int)compressedLength;
            if (reader.HasMemoryBuffer)
            {
                int startPos = (int)reader.Position;
                byte[] raw = reader.RawBuffer;
                reader.Skip(compInt);
                int headerLen = 2 + ((raw[startPos + 1] & 0x20) != 0 ? 4 : 0);
                if (headerLen >= compInt)
                {
                    Array.Clear(destBuffer, 0, expectedBytes);
                    return;
                }
                using var ms = new MemoryStream(raw, startPos + headerLen, compInt - headerLen, writable: false);
                using var dstream = new DeflateStream(ms, CompressionMode.Decompress, leaveOpen: true);
                int readTotal = 0;
                while (readTotal < expectedBytes)
                {
                    int n = dstream.Read(destBuffer, readTotal, expectedBytes - readTotal);
                    if (n <= 0)
                        break;
                    readTotal += n;
                }
                if (readTotal < expectedBytes)
                    Array.Clear(destBuffer, readTotal, expectedBytes - readTotal);
                return;
            }

            byte[] compScratch = ArrayPool<byte>.Shared.Rent(compInt);
            try
            {
                reader.ReadExactly(compScratch, 0, compInt);
                int headerLen = 2 + ((compScratch[1] & 0x20) != 0 ? 4 : 0);
                if (headerLen >= compInt)
                {
                    Array.Clear(destBuffer, 0, expectedBytes);
                    return;
                }
                using var ms = new MemoryStream(compScratch, headerLen, compInt - headerLen, writable: false);
                using var dstream = new DeflateStream(ms, CompressionMode.Decompress, leaveOpen: true);
                int readTotal = 0;
                while (readTotal < expectedBytes)
                {
                    int n = dstream.Read(destBuffer, readTotal, expectedBytes - readTotal);
                    if (n <= 0)
                        break;
                    readTotal += n;
                }
                if (readTotal < expectedBytes)
                    Array.Clear(destBuffer, readTotal, expectedBytes - readTotal);
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(compScratch);
            }
        }

        private static void UndoHorizontalPrediction(byte[] buffer, int width, int height, int bitDepth, int rowBytes)
        {
            if (bitDepth == 8)
            {
                for (int y = 0; y < height; y++)
                {
                    int rowOffset = y * rowBytes;
                    byte prev = buffer[rowOffset];
                    for (int x = 1; x < width; x++)
                    {
                        prev = (byte)(prev + buffer[rowOffset + x]);
                        buffer[rowOffset + x] = prev;
                    }
                }
            }
            else if (bitDepth == 16)
            {
                for (int y = 0; y < height; y++)
                {
                    int rowOffset = y * rowBytes;
                    ushort prev = (ushort)((buffer[rowOffset] << 8) | buffer[rowOffset + 1]);
                    for (int x = 1; x < width; x++)
                    {
                        int idx = rowOffset + (x << 1);
                        ushort delta = (ushort)((buffer[idx] << 8) | buffer[idx + 1]);
                        prev = (ushort)(prev + delta);
                        buffer[idx] = (byte)(prev >> 8);
                        buffer[idx + 1] = (byte)(prev & 0xFF);
                    }
                }
            }
            else if (bitDepth == 32)
            {
                byte[] rowCopy = ArrayPool<byte>.Shared.Rent(rowBytes);
                try
                {
                    for (int y = 0; y < height; y++)
                    {
                        int rowOffset = y * rowBytes;
                        byte prev = buffer[rowOffset];
                        rowCopy[0] = prev;
                        for (int i = 1; i < rowBytes; i++)
                        {
                            prev = (byte)(prev + buffer[rowOffset + i]);
                            rowCopy[i] = prev;
                        }
                        int p1 = width;
                        int p2 = width * 2;
                        int p3 = width * 3;
                        for (int x = 0; x < width; x++)
                        {
                            int dst = rowOffset + (x << 2);
                            buffer[dst] = rowCopy[x];
                            buffer[dst + 1] = rowCopy[p1 + x];
                            buffer[dst + 2] = rowCopy[p2 + x];
                            buffer[dst + 3] = rowCopy[p3 + x];
                        }
                    }
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(rowCopy);
                }
            }
        }
    }
}
#endif
