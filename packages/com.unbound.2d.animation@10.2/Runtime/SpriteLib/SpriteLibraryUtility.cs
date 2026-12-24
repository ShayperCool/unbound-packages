using System;
using System.Runtime.CompilerServices;

namespace UnityEngine.U2D.Animation
{
    internal static class SpriteLibraryUtility
    {
        private const int HashMask30 = 0x3FFFFFFF;
        private static readonly uint[] s_Crc32Table = BuildCrc32Table();

        private static uint[] BuildCrc32Table()
        {
            const uint poly = 0xEDB88320u;
            var table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int b = 0; b < 8; b++)
                    c = (c & 1u) != 0 ? (poly ^ (c >> 1)) : (c >> 1);
                table[i] = c;
            }
            return table;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static uint FeedByte(uint crc, byte b)
        {
            return s_Crc32Table[(crc ^ b) & 0xFFu] ^ (crc >> 8);
        }

        private static uint FeedUtf8String(uint crc, string value)
        {
            if (string.IsNullOrEmpty(value))
                return crc;

            int len = value.Length;
            uint[] table = s_Crc32Table;
            for (int i = 0; i < len; i++)
            {
                char ch = value[i];
                if (ch < 0x80)
                {
                    crc = table[(crc ^ (byte)ch) & 0xFFu] ^ (crc >> 8);
                }
                else if (ch < 0x800)
                {
                    crc = FeedByte(crc, (byte)(0xC0 | (ch >> 6)));
                    crc = FeedByte(crc, (byte)(0x80 | (ch & 0x3F)));
                }
                else if (char.IsHighSurrogate(ch) && i + 1 < len && char.IsLowSurrogate(value[i + 1]))
                {
                    int cp = char.ConvertToUtf32(ch, value[++i]);
                    crc = FeedByte(crc, (byte)(0xF0 | (cp >> 18)));
                    crc = FeedByte(crc, (byte)(0x80 | ((cp >> 12) & 0x3F)));
                    crc = FeedByte(crc, (byte)(0x80 | ((cp >> 6) & 0x3F)));
                    crc = FeedByte(crc, (byte)(0x80 | (cp & 0x3F)));
                }
                else if (char.IsSurrogate(ch))
                {
                    // Unpaired surrogate -> UTF-8 replacement character U+FFFD
                    crc = FeedByte(crc, 0xEF);
                    crc = FeedByte(crc, 0xBF);
                    crc = FeedByte(crc, 0xBD);
                }
                else
                {
                    crc = FeedByte(crc, (byte)(0xE0 | (ch >> 12)));
                    crc = FeedByte(crc, (byte)(0x80 | ((ch >> 6) & 0x3F)));
                    crc = FeedByte(crc, (byte)(0x80 | (ch & 0x3F)));
                }
            }
            return crc;
        }

        public static int GetStringHash(string value)
        {
            if (string.IsNullOrEmpty(value))
                return 0;

            uint crc = FeedUtf8String(0xFFFFFFFFu, value) ^ 0xFFFFFFFFu;
            return (int)(crc & HashMask30);
        }

        public static int GetCombinedHash(string category, string label)
        {
            if (string.IsNullOrEmpty(category) && string.IsNullOrEmpty(label))
                return 0;

            uint crc = 0xFFFFFFFFu;
            crc = FeedUtf8String(crc, category);
            crc = FeedByte(crc, (byte)'_');
            crc = FeedUtf8String(crc, label);
            crc ^= 0xFFFFFFFFu;
            return (int)(crc & HashMask30);
        }

        public static int Convert32BitTo30BitHash(int input)
        {
            return input & HashMask30;
        }

        public static unsafe int FloatToIntBits(float value)
        {
            return *(int*)&value;
        }

        public static unsafe float IntBitsToFloat(int value)
        {
            return *(float*)&value;
        }
    }
}
