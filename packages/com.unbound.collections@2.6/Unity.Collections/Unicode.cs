using System;
using System.Runtime.CompilerServices;
using Unity.Collections.LowLevel.Unsafe;

namespace Unity.Collections
{
    public unsafe struct Unicode
    {
        public const int kMaximumValidCodePoint = 0x10FFFF;

        public struct Rune
        {
            public int value;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public Rune(int codepoint)
            {
                value = codepoint;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static implicit operator Rune(char codepoint) => new Rune(codepoint);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static bool operator ==(Rune lhs, Rune rhs) => lhs.value == rhs.value;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static bool operator !=(Rune lhs, Rune rhs) => lhs.value != rhs.value;

            public override bool Equals(object obj) => obj is Rune r && r.value == value;

            public override int GetHashCode() => value;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static bool IsDigit(Rune r) => r.value >= '0' && r.value <= '9';

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public int LengthInUtf8Bytes()
            {
                if (value < 0) return 4;
                if (value <= 0x7F) return 1;
                if (value <= 0x7FF) return 2;
                if (value <= 0xFFFF) return 3;
                if (value <= 0x10FFFF) return 4;
                return 4;
            }
        }

        public static Rune ReplacementCharacter => new Rune(0xFFFD);
        public static Rune BadRune => new Rune(0);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsValidCodePoint(int codepoint)
        {
            if (codepoint < 0 || codepoint > kMaximumValidCodePoint) return false;
            if (codepoint >= 0xD800 && codepoint <= 0xDFFF) return false;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool NotTrailer(byte b) => (b & 0xC0) != 0x80;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ConversionError Utf8ToUcs(out Rune rune, byte* buffer, ref int index, int capacity)
        {
            rune = ReplacementCharacter;
            if (index >= capacity)
                return ConversionError.Overflow;

            byte b0 = buffer[index];
            if ((b0 & 0x80) == 0)
            {
                rune = new Rune(b0);
                index += 1;
                return ConversionError.None;
            }
            if ((b0 & 0xE0) == 0xC0)
            {
                if (index + 1 >= capacity) { index = capacity; return ConversionError.Overflow; }
                byte b1 = buffer[index + 1];
                if ((b1 & 0xC0) != 0x80) { index += 1; return ConversionError.Encoding; }
                int cp = ((b0 & 0x1F) << 6) | (b1 & 0x3F);
                index += 2;
                if (cp < 0x80) return ConversionError.Encoding;
                rune = new Rune(cp);
                return ConversionError.None;
            }
            if ((b0 & 0xF0) == 0xE0)
            {
                if (index + 2 >= capacity) { index = capacity; return ConversionError.Overflow; }
                byte b1 = buffer[index + 1];
                byte b2 = buffer[index + 2];
                if ((b1 & 0xC0) != 0x80 || (b2 & 0xC0) != 0x80) { index += 1; return ConversionError.Encoding; }
                int cp = ((b0 & 0x0F) << 12) | ((b1 & 0x3F) << 6) | (b2 & 0x3F);
                index += 3;
                if (cp < 0x800 || (cp >= 0xD800 && cp <= 0xDFFF)) return ConversionError.Encoding;
                rune = new Rune(cp);
                return ConversionError.None;
            }
            if ((b0 & 0xF8) == 0xF0)
            {
                if (index + 3 >= capacity) { index = capacity; return ConversionError.Overflow; }
                byte b1 = buffer[index + 1];
                byte b2 = buffer[index + 2];
                byte b3 = buffer[index + 3];
                if ((b1 & 0xC0) != 0x80 || (b2 & 0xC0) != 0x80 || (b3 & 0xC0) != 0x80) { index += 1; return ConversionError.Encoding; }
                int cp = ((b0 & 0x07) << 18) | ((b1 & 0x3F) << 12) | ((b2 & 0x3F) << 6) | (b3 & 0x3F);
                index += 4;
                if (cp < 0x10000 || cp > kMaximumValidCodePoint) return ConversionError.Encoding;
                rune = new Rune(cp);
                return ConversionError.None;
            }

            index += 1;
            return ConversionError.Encoding;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ConversionError Utf16ToUcs(out Rune rune, char* buffer, ref int index, int capacity)
        {
            rune = ReplacementCharacter;
            if (index >= capacity)
                return ConversionError.Overflow;

            char c0 = buffer[index];
            if (c0 >= 0xD800 && c0 <= 0xDBFF)
            {
                if (index + 1 >= capacity) { index += 1; return ConversionError.Encoding; }
                char c1 = buffer[index + 1];
                if (c1 >= 0xDC00 && c1 <= 0xDFFF)
                {
                    int cp = 0x10000 + (((c0 - 0xD800) << 10) | (c1 - 0xDC00));
                    rune = new Rune(cp);
                    index += 2;
                    return ConversionError.None;
                }
                index += 1;
                return ConversionError.Encoding;
            }
            if (c0 >= 0xDC00 && c0 <= 0xDFFF)
            {
                index += 1;
                return ConversionError.Encoding;
            }

            rune = new Rune(c0);
            index += 1;
            return ConversionError.None;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ConversionError UcsToUtf8(byte* buffer, ref int index, int capacity, Rune rune)
        {
            int cp = rune.value;
            if (!IsValidCodePoint(cp))
                return ConversionError.CodePoint;

            if (cp <= 0x7F)
            {
                if (index + 1 > capacity) return ConversionError.Overflow;
                buffer[index++] = (byte)cp;
                return ConversionError.None;
            }
            if (cp <= 0x7FF)
            {
                if (index + 2 > capacity) return ConversionError.Overflow;
                buffer[index++] = (byte)(0xC0 | (cp >> 6));
                buffer[index++] = (byte)(0x80 | (cp & 0x3F));
                return ConversionError.None;
            }
            if (cp <= 0xFFFF)
            {
                if (index + 3 > capacity) return ConversionError.Overflow;
                buffer[index++] = (byte)(0xE0 | (cp >> 12));
                buffer[index++] = (byte)(0x80 | ((cp >> 6) & 0x3F));
                buffer[index++] = (byte)(0x80 | (cp & 0x3F));
                return ConversionError.None;
            }
            if (index + 4 > capacity) return ConversionError.Overflow;
            buffer[index++] = (byte)(0xF0 | (cp >> 18));
            buffer[index++] = (byte)(0x80 | ((cp >> 12) & 0x3F));
            buffer[index++] = (byte)(0x80 | ((cp >> 6) & 0x3F));
            buffer[index++] = (byte)(0x80 | (cp & 0x3F));
            return ConversionError.None;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ConversionError UcsToUtf16(char* buffer, ref int index, int capacity, Rune rune)
        {
            int cp = rune.value;
            if (!IsValidCodePoint(cp))
                return ConversionError.CodePoint;

            if (cp <= 0xFFFF)
            {
                if (index + 1 > capacity) return ConversionError.Overflow;
                buffer[index++] = (char)cp;
                return ConversionError.None;
            }
            if (index + 2 > capacity) return ConversionError.Overflow;
            cp -= 0x10000;
            buffer[index++] = (char)(0xD800 | (cp >> 10));
            buffer[index++] = (char)(0xDC00 | (cp & 0x3FF));
            return ConversionError.None;
        }

        public static ConversionError Utf16ToUtf8(char* utf16Buffer, int utf16Length, byte* utf8Buffer, out int utf8Length, int utf8Capacity)
        {
            int srcIdx = 0;
            int dstIdx = 0;
            while (srcIdx < utf16Length)
            {
                char c = utf16Buffer[srcIdx];
                if (c <= 0x7F)
                {
                    if (dstIdx >= utf8Capacity)
                    {
                        utf8Length = dstIdx;
                        return ConversionError.Overflow;
                    }
                    utf8Buffer[dstIdx++] = (byte)c;
                    srcIdx++;
                    continue;
                }

                Utf16ToUcs(out Rune rune, utf16Buffer, ref srcIdx, utf16Length);
                var err = UcsToUtf8(utf8Buffer, ref dstIdx, utf8Capacity, rune);
                if (err != ConversionError.None)
                {
                    utf8Length = dstIdx;
                    return err;
                }
            }
            utf8Length = dstIdx;
            return ConversionError.None;
        }

        public static ConversionError Utf8ToUtf16(byte* utf8Buffer, int utf8Length, char* utf16Buffer, out int utf16Length, int utf16Capacity)
        {
            int srcIdx = 0;
            int dstIdx = 0;
            while (srcIdx < utf8Length)
            {
                byte b = utf8Buffer[srcIdx];
                if ((b & 0x80) == 0)
                {
                    if (dstIdx >= utf16Capacity)
                    {
                        utf16Length = dstIdx;
                        return ConversionError.Overflow;
                    }
                    utf16Buffer[dstIdx++] = (char)b;
                    srcIdx++;
                    continue;
                }

                Utf8ToUcs(out Rune rune, utf8Buffer, ref srcIdx, utf8Length);
                var err = UcsToUtf16(utf16Buffer, ref dstIdx, utf16Capacity, rune);
                if (err != ConversionError.None)
                {
                    utf16Length = dstIdx;
                    return err;
                }
            }
            utf16Length = dstIdx;
            return ConversionError.None;
        }

        public static ConversionError Utf8ToUtf8(byte* srcBuffer, int srcLength, byte* destBuffer, out int destLength, int destCapacity)
        {
            if (srcLength <= destCapacity)
            {
                if (srcLength > 0)
                    UnsafeUtility.MemCpy(destBuffer, srcBuffer, srcLength);
                destLength = srcLength;
                return ConversionError.None;
            }

            // Truncate on UTF-8 codepoint boundary so we never split a multi-byte character
            int len = destCapacity;
            while (len > 0 && !NotTrailer(srcBuffer[len]))
                len--;
            if (len > 0)
                UnsafeUtility.MemCpy(destBuffer, srcBuffer, len);
            destLength = len;
            return ConversionError.Overflow;
        }
    }

    public static unsafe class UTF8ArrayUnsafeUtility
    {
        public static CopyError Copy(byte* dest, out int destLength, int destUTF8MaxLengthInBytes, char* src, int srcLength)
        {
            var err = Unicode.Utf16ToUtf8(src, srcLength, dest, out destLength, destUTF8MaxLengthInBytes);
            return err == ConversionError.None ? CopyError.None : CopyError.Truncation;
        }

        public static CopyError Copy(byte* dest, out ushort destLength, ushort destUTF8MaxLengthInBytes, char* src, int srcLength)
        {
            var err = Unicode.Utf16ToUtf8(src, srcLength, dest, out int len, destUTF8MaxLengthInBytes);
            destLength = (ushort)len;
            return err == ConversionError.None ? CopyError.None : CopyError.Truncation;
        }

        public static CopyError Copy(byte* dest, out int destLength, int destUTF8MaxLengthInBytes, byte* src, int srcLength)
        {
            var err = Unicode.Utf8ToUtf8(src, srcLength, dest, out destLength, destUTF8MaxLengthInBytes);
            return err == ConversionError.None ? CopyError.None : CopyError.Truncation;
        }

        public static CopyError Copy(byte* dest, out ushort destLength, ushort destUTF8MaxLengthInBytes, byte* src, ushort srcLength)
        {
            var err = Unicode.Utf8ToUtf8(src, srcLength, dest, out int len, destUTF8MaxLengthInBytes);
            destLength = (ushort)len;
            return err == ConversionError.None ? CopyError.None : CopyError.Truncation;
        }

        public static CopyError Copy(char* dest, out int destLength, int destUCS2MaxLengthInChars, byte* src, int srcLength)
        {
            var err = Unicode.Utf8ToUtf16(src, srcLength, dest, out destLength, destUCS2MaxLengthInChars);
            return err == ConversionError.None ? CopyError.None : CopyError.Truncation;
        }

        public static CopyError Copy(char* dest, out ushort destLength, ushort destUCS2MaxLengthInChars, byte* src, ushort srcLength)
        {
            var err = Unicode.Utf8ToUtf16(src, srcLength, dest, out int len, destUCS2MaxLengthInChars);
            destLength = (ushort)len;
            return err == ConversionError.None ? CopyError.None : CopyError.Truncation;
        }

        public static FormatError AppendUTF8Bytes(byte* dest, ref int destLength, int destCapacity, byte* src, int srcLength)
        {
            if (destLength + srcLength > destCapacity)
                return FormatError.Overflow;
            if (srcLength > 0)
                UnsafeUtility.MemCpy(dest + destLength, src, srcLength);
            destLength += srcLength;
            return FormatError.None;
        }

        public static CopyError Append(byte* dest, ref ushort destLength, ushort destUTF8MaxLengthInBytes, byte* src, ushort srcLength)
        {
            var err = Unicode.Utf8ToUtf8(src, srcLength, dest + destLength, out int copied, destUTF8MaxLengthInBytes - destLength);
            destLength = (ushort)(destLength + copied);
            return err == ConversionError.None ? CopyError.None : CopyError.Truncation;
        }

        public static CopyError Append(byte* dest, ref ushort destLength, ushort destUTF8MaxLengthInBytes, char* src, int srcLength)
        {
            var err = Unicode.Utf16ToUtf8(src, srcLength, dest + destLength, out int copied, destUTF8MaxLengthInBytes - destLength);
            destLength = (ushort)(destLength + copied);
            return err == ConversionError.None ? CopyError.None : CopyError.Truncation;
        }

        public static CopyError Append(char* dest, ref ushort destLength, ushort destUCS2MaxLengthInChars, byte* src, ushort srcLength)
        {
            var err = Unicode.Utf8ToUtf16(src, srcLength, dest + destLength, out int copied, destUCS2MaxLengthInChars - destLength);
            destLength = (ushort)(destLength + copied);
            return err == ConversionError.None ? CopyError.None : CopyError.Truncation;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool EqualsUTF8Bytes(byte* aBytes, int aLength, byte* bBytes, int bLength)
        {
            if (aLength != bLength) return false;
            if (aLength == 0) return true;
            return UnsafeUtility.MemCmp(aBytes, bBytes, aLength) == 0;
        }

        public static int StrCmp(byte* utf8BufferA, int utf8LengthInBytesA, byte* utf8BufferB, int utf8LengthInBytesB)
        {
            int idxA = 0, idxB = 0;
            while (idxA < utf8LengthInBytesA && idxB < utf8LengthInBytesB)
            {
                Unicode.Utf8ToUcs(out var rA, utf8BufferA, ref idxA, utf8LengthInBytesA);
                Unicode.Utf8ToUcs(out var rB, utf8BufferB, ref idxB, utf8LengthInBytesB);
                if (rA.value != rB.value)
                    return rA.value < rB.value ? -1 : 1;
            }
            if (idxA < utf8LengthInBytesA) return 1;
            if (idxB < utf8LengthInBytesB) return -1;
            return 0;
        }

        public static int StrCmp(char* utf16BufferA, int utf16LengthInCharsA, char* utf16BufferB, int utf16LengthInCharsB)
        {
            int idxA = 0, idxB = 0;
            while (idxA < utf16LengthInCharsA && idxB < utf16LengthInCharsB)
            {
                Unicode.Utf16ToUcs(out var rA, utf16BufferA, ref idxA, utf16LengthInCharsA);
                Unicode.Utf16ToUcs(out var rB, utf16BufferB, ref idxB, utf16LengthInCharsB);
                if (rA.value != rB.value)
                    return rA.value < rB.value ? -1 : 1;
            }
            if (idxA < utf16LengthInCharsA) return 1;
            if (idxB < utf16LengthInCharsB) return -1;
            return 0;
        }

        public static int StrCmp(byte* utf8Buffer, int utf8LengthInBytes, char* utf16Buffer, int utf16LengthInChars)
        {
            int idxA = 0, idxB = 0;
            while (idxA < utf8LengthInBytes && idxB < utf16LengthInChars)
            {
                Unicode.Utf8ToUcs(out var rA, utf8Buffer, ref idxA, utf8LengthInBytes);
                Unicode.Utf16ToUcs(out var rB, utf16Buffer, ref idxB, utf16LengthInChars);
                if (rA.value != rB.value)
                    return rA.value < rB.value ? -1 : 1;
            }
            if (idxA < utf8LengthInBytes) return 1;
            if (idxB < utf16LengthInChars) return -1;
            return 0;
        }

        public static int StrCmp(char* utf16Buffer, int utf16LengthInChars, byte* utf8Buffer, int utf8LengthInBytes)
        {
            return -StrCmp(utf8Buffer, utf8LengthInBytes, utf16Buffer, utf16LengthInChars);
        }
    }
}
