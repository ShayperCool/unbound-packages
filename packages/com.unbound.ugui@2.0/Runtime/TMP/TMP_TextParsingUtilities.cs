// Clean-room Unbound TMP_TextParsingUtilities (MIT License)
using System;

namespace TMPro
{
    public partial class TMP_TextParsingUtilities
    {
        private static readonly TMP_TextParsingUtilities s_Instance = new TMP_TextParsingUtilities();
        public static TMP_TextParsingUtilities instance => s_Instance;

        public static int GetHashCode(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            int hashCode = 0;
            for (int i = 0; i < s.Length; i++)
                hashCode = ((hashCode << 5) + hashCode) ^ ToUpperASCIIFast(s[i]);
            return hashCode;
        }

        public static int GetHashCodeCaseSensitive(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            int hashCode = 0;
            for (int i = 0; i < s.Length; i++)
                hashCode = ((hashCode << 5) + hashCode) ^ s[i];
            return hashCode;
        }

        public static char ToLowerASCIIFast(char c) => (c >= 'A' && c <= 'Z') ? (char)(c + 32) : c;
        public static char ToUpperASCIIFast(char c) => (c >= 'a' && c <= 'z') ? (char)(c - 32) : c;
        public static uint ToUpperASCIIFast(uint c) => (c >= 'a' && c <= 'z') ? (c - 32u) : c;
        public static uint ToLowerASCIIFast(uint c) => (c >= 'A' && c <= 'Z') ? (c + 32u) : c;

        public static bool IsHighSurrogate(uint c) => c >= 0xD800u && c <= 0xDBFFu;
        public static bool IsLowSurrogate(uint c) => c >= 0xDC00u && c <= 0xDFFFu;

        public static uint ConvertToUTF32(uint highSurrogate, uint lowSurrogate)
        {
            return ((highSurrogate - 0xD800u) * 0x400u) + (lowSurrogate - 0xDC00u) + 0x10000u;
        }
    }
}
