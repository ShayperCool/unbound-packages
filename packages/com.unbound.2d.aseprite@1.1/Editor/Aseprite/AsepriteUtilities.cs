#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;

namespace UnityEditor.U2D.Aseprite
{
    internal static class AsepriteUtilities
    {
        public static string ReadString(BinaryReader reader)
        {
            ushort byteLength = reader.ReadUInt16();
            if (byteLength == 0)
                return string.Empty;

            if (byteLength <= 256)
            {
                Span<byte> stackBuf = stackalloc byte[byteLength];
                int read = reader.Read(stackBuf);
                if (read < byteLength)
                    throw new EndOfStreamException("Unexpected end of stream while reading Aseprite string.");
                return Encoding.UTF8.GetString(stackBuf);
            }

            byte[] bytes = reader.ReadBytes(byteLength);
            if (bytes.Length < byteLength)
                throw new EndOfStreamException("Unexpected end of stream while reading Aseprite string.");
            return Encoding.UTF8.GetString(bytes);
        }

        public static void SkipBytes(BinaryReader reader, int count)
        {
            if (count <= 0)
                return;
            var stream = reader.BaseStream;
            if (stream.CanSeek)
            {
                long target = stream.Position + count;
                if (target > stream.Length)
                    throw new EndOfStreamException("Unexpected end of stream while skipping bytes.");
                stream.Position = target;
            }
            else
            {
                byte[] skipped = reader.ReadBytes(count);
                if (skipped.Length < count)
                    throw new EndOfStreamException("Unexpected end of stream while skipping bytes.");
            }
        }
    }
}
#endif
