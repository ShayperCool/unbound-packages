#if UNITY_EDITOR
using System;
using System.Buffers;
using System.IO;
using System.IO.Compression;

namespace UnityEditor.U2D.Aseprite
{
    internal static class Zlib
    {
        /// <summary>
        /// Inflates an RFC 1950 zlib stream from <paramref name="compressed"/> into <paramref name="destination"/>.
        /// Returns the number of uncompressed bytes written.
        /// </summary>
        public static int Decompress(byte[] compressed, int offset, int length, byte[] destination, int expectedLength)
        {
            if (compressed == null)
                throw new ArgumentNullException(nameof(compressed));
            if (destination == null)
                throw new ArgumentNullException(nameof(destination));
            if (length < 2)
                throw new InvalidDataException("Zlib stream is too short to contain a valid header.");

            byte cmf = compressed[offset];
            byte flg = compressed[offset + 1];

            int compressionMethod = cmf & 0x0F;
            if (compressionMethod != 8)
                throw new InvalidDataException($"Unsupported zlib compression method: {compressionMethod}.");

            if (((cmf << 8) | flg) % 31 != 0)
                throw new InvalidDataException("Invalid zlib header checksum.");

            int dataOffset = offset + 2;
            int dataLength = length - 2;

            // Skip optional 4-byte preset dictionary identifier (FDICT bit)
            if ((flg & 0x20) != 0)
            {
                if (dataLength < 4)
                    throw new InvalidDataException("Truncated zlib FDICT header.");
                dataOffset += 4;
                dataLength -= 4;
            }

            // Strip trailing 4-byte Adler-32 checksum if present so DeflateStream sees raw DEFLATE payload
            if (dataLength >= 4)
                dataLength -= 4;

            using var ms = new MemoryStream(compressed, dataOffset, dataLength, writable: false);
            using var deflate = new DeflateStream(ms, CompressionMode.Decompress, leaveOpen: true);

            int totalRead = 0;
            while (totalRead < expectedLength)
            {
                int read = deflate.Read(destination, totalRead, expectedLength - totalRead);
                if (read <= 0)
                    break;
                totalRead += read;
            }
            return totalRead;
        }

        /// <summary>
        /// Inflates an RFC 1950 zlib stream when the exact uncompressed size is not required, discarding output.
        /// Uses pooled buffers to avoid managed heap allocations.
        /// </summary>
        public static void DecompressAndDiscard(byte[] compressed, int offset, int length)
        {
            if (compressed == null || length < 2)
                return;

            byte cmf = compressed[offset];
            byte flg = compressed[offset + 1];
            if ((cmf & 0x0F) != 8 || (((cmf << 8) | flg) % 31) != 0)
                return;

            int dataOffset = offset + 2;
            int dataLength = length - 2;
            if ((flg & 0x20) != 0)
            {
                if (dataLength < 4)
                    return;
                dataOffset += 4;
                dataLength -= 4;
            }
            if (dataLength >= 4)
                dataLength -= 4;

            byte[] scratch = ArrayPool<byte>.Shared.Rent(4096);
            try
            {
                using var ms = new MemoryStream(compressed, dataOffset, dataLength, writable: false);
                using var deflate = new DeflateStream(ms, CompressionMode.Decompress, leaveOpen: true);
                while (deflate.Read(scratch, 0, scratch.Length) > 0)
                {
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(scratch);
            }
        }
    }
}
#endif
