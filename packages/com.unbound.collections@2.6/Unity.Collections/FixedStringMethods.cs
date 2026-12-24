using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using Unity.Collections.LowLevel.Unsafe;

namespace Unity.Collections
{
    public static unsafe class FixedStringMethods
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static FormatError AppendRawByte<T>(this ref T fs, byte a)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            int len = fs.Length;
            if (!fs.TryResize(len + 1, NativeArrayOptions.UninitializedMemory))
                return FormatError.Overflow;
            fs.GetUnsafePtr()[len] = a;
            return FormatError.None;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static FormatError Append<T>(this ref T fs, Unicode.Rune rune)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            int len = fs.Length;
            int runeBytes = rune.LengthInUtf8Bytes();
            if (!fs.TryResize(len + runeBytes, NativeArrayOptions.UninitializedMemory))
                return FormatError.Overflow;
            int idx = len;
            var err = Unicode.UcsToUtf8(fs.GetUnsafePtr(), ref idx, len + runeBytes, rune);
            if (err != ConversionError.None)
            {
                fs.TryResize(len, NativeArrayOptions.UninitializedMemory);
                return FormatError.Overflow;
            }
            return FormatError.None;
        }

        public static FormatError Append<T>(this ref T fs, Unicode.Rune rune, int count)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            if (count <= 0) return FormatError.None;
            int oldLen = fs.Length;
            int runeBytes = rune.LengthInUtf8Bytes();
            long newLen = (long)oldLen + (long)runeBytes * count;
            if (newLen > int.MaxValue || !fs.TryResize((int)newLen, NativeArrayOptions.UninitializedMemory))
                return FormatError.Overflow;
            byte* dst = fs.GetUnsafePtr();
            int idx = oldLen;
            int cap = (int)newLen;
            for (int i = 0; i < count; i++)
            {
                if (Unicode.UcsToUtf8(dst, ref idx, cap, rune) != ConversionError.None)
                {
                    fs.TryResize(oldLen, NativeArrayOptions.UninitializedMemory);
                    return FormatError.Overflow;
                }
            }
            return FormatError.None;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static FormatError Append<T>(this ref T fs, char ch)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            => Append(ref fs, (Unicode.Rune)ch);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static FormatError Append<T>(this ref T fs, byte* utf8Bytes, int utf8BytesLength)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            if (utf8BytesLength <= 0) return FormatError.None;
            int oldLen = fs.Length;
            if (!fs.TryResize(oldLen + utf8BytesLength, NativeArrayOptions.UninitializedMemory))
                return FormatError.Overflow;
            UnsafeUtility.MemCpy(fs.GetUnsafePtr() + oldLen, utf8Bytes, utf8BytesLength);
            return FormatError.None;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static FormatError Append<T, T2>(this ref T fs, in T2 input)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where T2 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref T2 src = ref UnsafeUtilityExtensions.AsRef(in input);
            return Append(ref fs, src.GetUnsafePtr(), src.Length);
        }

        public static FormatError Append<T>(this ref T fs, string s)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            if (string.IsNullOrEmpty(s)) return FormatError.None;
            int oldLen = fs.Length;
            // Fast UTF-8 byte count first so overflow leaves existing bytes untouched
            int needed = 0;
            fixed (char* src = s)
            {
                int i = 0;
                int n = s.Length;
                while (i < n)
                {
                    char c = src[i];
                    if (c <= 0x7F) { needed += 1; i++; }
                    else
                    {
                        Unicode.Utf16ToUcs(out var r, src, ref i, n);
                        needed += r.LengthInUtf8Bytes();
                    }
                }
                if (!fs.TryResize(oldLen + needed, NativeArrayOptions.UninitializedMemory))
                    return FormatError.Overflow;
                Unicode.Utf16ToUtf8(src, n, fs.GetUnsafePtr() + oldLen, out int written, needed);
                if (written != needed)
                    fs.TryResize(oldLen + written, NativeArrayOptions.UninitializedMemory);
            }
            return FormatError.None;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static FormatError Append<T>(this ref T fs, long input)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            byte* tmp = stackalloc byte[24];
            int idx = 24;
            bool neg = input < 0;
            ulong v = neg ? (ulong)(-(input + 1)) + 1uL : (ulong)input;
            do
            {
                ulong q = v / 10uL;
                tmp[--idx] = (byte)('0' + (v - q * 10uL));
                v = q;
            } while (v != 0);
            if (neg) tmp[--idx] = (byte)'-';
            return Append(ref fs, tmp + idx, 24 - idx);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static FormatError Append<T>(this ref T fs, int input)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            byte* tmp = stackalloc byte[16];
            int idx = 16;
            bool neg = input < 0;
            uint v = neg ? (uint)(-(input + 1)) + 1u : (uint)input;
            do
            {
                uint q = v / 10u;
                tmp[--idx] = (byte)('0' + (v - q * 10u));
                v = q;
            } while (v != 0);
            if (neg) tmp[--idx] = (byte)'-';
            return Append(ref fs, tmp + idx, 16 - idx);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static FormatError Append<T>(this ref T fs, ulong input)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            byte* tmp = stackalloc byte[24];
            int idx = 24;
            ulong v = input;
            do
            {
                ulong q = v / 10uL;
                tmp[--idx] = (byte)('0' + (v - q * 10uL));
                v = q;
            } while (v != 0);
            return Append(ref fs, tmp + idx, 24 - idx);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static FormatError Append<T>(this ref T fs, uint input)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            byte* tmp = stackalloc byte[16];
            int idx = 16;
            uint v = input;
            do
            {
                uint q = v / 10u;
                tmp[--idx] = (byte)('0' + (v - q * 10u));
                v = q;
            } while (v != 0);
            return Append(ref fs, tmp + idx, 16 - idx);
        }

        public static FormatError Append<T>(this ref T fs, float input, char decimalSeparator = '.')
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            Span<char> cbuf = stackalloc char[64];
            if (!input.TryFormat(cbuf, out int charsWritten, default, CultureInfo.InvariantCulture))
                return FormatError.Overflow;
            byte* bbuf = stackalloc byte[64];
            int outLen = 0;
            for (int i = 0; i < charsWritten; i++)
            {
                char c = cbuf[i];
                if (c == '.') c = decimalSeparator;
                if (c <= 0x7F)
                    bbuf[outLen++] = (byte)c;
                else
                    Unicode.UcsToUtf8(bbuf, ref outLen, 64, (Unicode.Rune)c);
            }
            return Append(ref fs, bbuf, outLen);
        }

        public static CopyError CopyFrom<T, T2>(this ref T fs, in T2 input)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where T2 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref T2 src = ref UnsafeUtilityExtensions.AsRef(in input);
            int len = src.Length;
            if (!fs.TryResize(len, NativeArrayOptions.UninitializedMemory))
                return CopyError.Truncation;
            if (len > 0)
                UnsafeUtility.MemCpy(fs.GetUnsafePtr(), src.GetUnsafePtr(), len);
            return CopyError.None;
        }

        public static CopyError CopyFromTruncated<T, T2>(this ref T fs, in T2 input)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where T2 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref T2 src = ref UnsafeUtilityExtensions.AsRef(in input);
            int cap = fs.Capacity;
            int srcLen = src.Length;
            if (srcLen <= cap)
            {
                fs.TryResize(srcLen, NativeArrayOptions.UninitializedMemory);
                if (srcLen > 0)
                    UnsafeUtility.MemCpy(fs.GetUnsafePtr(), src.GetUnsafePtr(), srcLen);
                return CopyError.None;
            }
            fs.TryResize(cap, NativeArrayOptions.UninitializedMemory);
            var err = UTF8ArrayUnsafeUtility.Copy(fs.GetUnsafePtr(), out int destLen, cap, src.GetUnsafePtr(), srcLen);
            fs.TryResize(destLen, NativeArrayOptions.UninitializedMemory);
            return err;
        }

        public static CopyError CopyFrom<T>(this ref T fs, string s)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            if (string.IsNullOrEmpty(s))
            {
                fs.Clear();
                return CopyError.None;
            }
            int needed = 0;
            fixed (char* src = s)
            {
                int i = 0;
                int n = s.Length;
                while (i < n)
                {
                    char c = src[i];
                    if (c <= 0x7F) { needed += 1; i++; }
                    else
                    {
                        Unicode.Utf16ToUcs(out var r, src, ref i, n);
                        needed += r.LengthInUtf8Bytes();
                    }
                }
                if (!fs.TryResize(needed, NativeArrayOptions.UninitializedMemory))
                    return CopyError.Truncation;
                Unicode.Utf16ToUtf8(src, n, fs.GetUnsafePtr(), out int written, needed);
                if (written != needed)
                    fs.TryResize(written, NativeArrayOptions.UninitializedMemory);
            }
            return CopyError.None;
        }

        public static CopyError CopyFromTruncated<T>(this ref T fs, string s)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            fs.Clear();
            if (string.IsNullOrEmpty(s)) return CopyError.None;
            int cap = fs.Capacity;
            fs.TryResize(cap, NativeArrayOptions.UninitializedMemory);
            fixed (char* src = s)
            {
                var err = UTF8ArrayUnsafeUtility.Copy(fs.GetUnsafePtr(), out int destLen, cap, src, s.Length);
                fs.TryResize(destLen, NativeArrayOptions.UninitializedMemory);
                return err;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int CompareTo<T>(this ref T fs, byte* bytes, int bytesLen)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            => new ReadOnlySpan<byte>(fs.GetUnsafePtr(), fs.Length).SequenceCompareTo(new ReadOnlySpan<byte>(bytes, bytesLen));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int CompareTo<T, T2>(this ref T fs, in T2 other)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where T2 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref T2 o = ref UnsafeUtilityExtensions.AsRef(in other);
            return new ReadOnlySpan<byte>(fs.GetUnsafePtr(), fs.Length).SequenceCompareTo(new ReadOnlySpan<byte>(o.GetUnsafePtr(), o.Length));
        }

        internal static int CompareTo<T>(this ref T fs, string other)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            if (other == null) return 1;
            fixed (char* p = other)
                return UTF8ArrayUnsafeUtility.StrCmp(fs.GetUnsafePtr(), fs.Length, p, other.Length);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Equals<T>(this ref T fs, byte* bytes, int bytesLen)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            => UTF8ArrayUnsafeUtility.EqualsUTF8Bytes(fs.GetUnsafePtr(), fs.Length, bytes, bytesLen);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Equals<T, T2>(this ref T fs, in T2 other)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where T2 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref T2 o = ref UnsafeUtilityExtensions.AsRef(in other);
            return UTF8ArrayUnsafeUtility.EqualsUTF8Bytes(fs.GetUnsafePtr(), fs.Length, o.GetUnsafePtr(), o.Length);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int ComputeHashCode<T>(this ref T fs)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            => (int)CollectionHelper.Hash(fs.GetUnsafePtr(), fs.Length);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int EffectiveSizeOf<T>(this ref T fs)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            => sizeof(ushort) + fs.Length + 1;

        public static string ConvertToString<T>(this ref T fs)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            int len = fs.Length;
            if (len == 0) return string.Empty;
            return System.Text.Encoding.UTF8.GetString(fs.GetUnsafePtr(), len);
        }

        public static Unicode.Rune Peek<T>(this ref T fs, int index)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            if ((uint)index >= (uint)fs.Length) return Unicode.BadRune;
            int idx = index;
            Unicode.Utf8ToUcs(out var r, fs.GetUnsafePtr(), ref idx, fs.Length);
            return r;
        }

        public static Unicode.Rune Read<T>(this ref T fs, ref int index)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            if ((uint)index >= (uint)fs.Length) return Unicode.BadRune;
            Unicode.Utf8ToUcs(out var r, fs.GetUnsafePtr(), ref index, fs.Length);
            return r;
        }

        public static FormatError Write<T>(this ref T fs, ref int index, Unicode.Rune rune)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            if (index < 0) return FormatError.Overflow;
            var err = Unicode.UcsToUtf8(fs.GetUnsafePtr(), ref index, fs.Capacity, rune);
            return err == ConversionError.None ? FormatError.None : FormatError.Overflow;
        }

        public static int IndexOf<T>(this ref T fs, byte* bytes, int bytesLen, int startIndex, int distance = int.MaxValue)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            int len = fs.Length;
            if (distance <= 0) return -1;
            if (bytesLen == 0) return (startIndex >= 0 && startIndex <= len) ? startIndex : -1;
            if (startIndex < 0 || startIndex >= len || bytesLen > len - startIndex) return -1;
            long maxStartL = Math.Min((long)(len - bytesLen), (long)startIndex + (long)distance - 1L);
            int maxStart = (int)maxStartL;
            byte* hay = fs.GetUnsafePtr();
            byte first = bytes[0];
            for (int i = startIndex; i <= maxStart; i++)
            {
                if (hay[i] == first && (bytesLen == 1 || UnsafeUtility.MemCmp(hay + i, bytes, bytesLen) == 0))
                    return i;
            }
            return -1;
        }

        public static int IndexOf<T>(this ref T fs, byte* bytes, int bytesLen)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            => IndexOf(ref fs, bytes, bytesLen, 0, int.MaxValue);

        public static int IndexOf<T, T2>(this ref T fs, in T2 other)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where T2 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref T2 o = ref UnsafeUtilityExtensions.AsRef(in other);
            return IndexOf(ref fs, o.GetUnsafePtr(), o.Length, 0, int.MaxValue);
        }

        public static int IndexOf<T, T2>(this ref T fs, in T2 other, int startIndex, int distance = int.MaxValue)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where T2 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref T2 o = ref UnsafeUtilityExtensions.AsRef(in other);
            return IndexOf(ref fs, o.GetUnsafePtr(), o.Length, startIndex, distance);
        }

        public static int IndexOf<T>(this ref T fs, Unicode.Rune rune)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            byte* tmp = stackalloc byte[4];
            int len = 0;
            if (Unicode.UcsToUtf8(tmp, ref len, 4, rune) != ConversionError.None) return -1;
            return IndexOf(ref fs, tmp, len, 0, int.MaxValue);
        }

        public static int LastIndexOf<T>(this ref T fs, byte* bytes, int bytesLen, int startIndex, int distance = int.MaxValue)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            int len = fs.Length;
            if (distance <= 0 || startIndex < 0) return -1;
            if (bytesLen == 0) return Math.Min(startIndex, len);
            if (bytesLen > len) return -1;
            int hi = Math.Min(startIndex, len - bytesLen);
            long loL = Math.Max(0L, (long)startIndex - (long)distance + 1L);
            int lo = (int)loL;
            byte* hay = fs.GetUnsafePtr();
            byte first = bytes[0];
            for (int i = hi; i >= lo; i--)
            {
                if (hay[i] == first && (bytesLen == 1 || UnsafeUtility.MemCmp(hay + i, bytes, bytesLen) == 0))
                    return i;
            }
            return -1;
        }

        public static int LastIndexOf<T>(this ref T fs, byte* bytes, int bytesLen)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            => LastIndexOf(ref fs, bytes, bytesLen, fs.Length - bytesLen, int.MaxValue);

        public static int LastIndexOf<T, T2>(this ref T fs, in T2 other)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where T2 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref T2 o = ref UnsafeUtilityExtensions.AsRef(in other);
            return LastIndexOf(ref fs, o.GetUnsafePtr(), o.Length);
        }

        public static int LastIndexOf<T, T2>(this ref T fs, in T2 other, int startIndex, int distance = int.MaxValue)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where T2 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref T2 o = ref UnsafeUtilityExtensions.AsRef(in other);
            return LastIndexOf(ref fs, o.GetUnsafePtr(), o.Length, startIndex, distance);
        }

        public static int LastIndexOf<T>(this ref T fs, Unicode.Rune rune)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            byte* tmp = stackalloc byte[4];
            int len = 0;
            if (Unicode.UcsToUtf8(tmp, ref len, 4, rune) != ConversionError.None) return -1;
            return LastIndexOf(ref fs, tmp, len);
        }

        public static bool Contains<T, T2>(this ref T fs, in T2 other)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where T2 : unmanaged, INativeList<byte>, IUTF8Bytes
            => IndexOf(ref fs, in other) != -1;

        public static bool StartsWith<T>(this ref T fs, Unicode.Rune rune)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            => fs.Length > 0 && Peek(ref fs, 0) == rune;

        public static bool StartsWith<T, U>(this ref T fs, in U other)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where U : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref U o = ref UnsafeUtilityExtensions.AsRef(in other);
            if (o.Length > fs.Length) return false;
            return o.Length == 0 || UnsafeUtility.MemCmp(fs.GetUnsafePtr(), o.GetUnsafePtr(), o.Length) == 0;
        }

        public static bool EndsWith<T>(this ref T fs, Unicode.Rune rune)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            byte* tmp = stackalloc byte[4];
            int len = 0;
            if (Unicode.UcsToUtf8(tmp, ref len, 4, rune) != ConversionError.None) return false;
            if (len > fs.Length) return false;
            return UnsafeUtility.MemCmp(fs.GetUnsafePtr() + fs.Length - len, tmp, len) == 0;
        }

        public static bool EndsWith<T, U>(this ref T fs, in U other)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where U : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref U o = ref UnsafeUtilityExtensions.AsRef(in other);
            if (o.Length > fs.Length) return false;
            return o.Length == 0 || UnsafeUtility.MemCmp(fs.GetUnsafePtr() + fs.Length - o.Length, o.GetUnsafePtr(), o.Length) == 0;
        }

        public static T Substring<T>(this ref T str, int startIndex)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            => Substring(ref str, startIndex, str.Length - startIndex);

        public static T Substring<T>(this ref T str, int startIndex, int length)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            T result = default;
            int totalLen = str.Length;
            if (startIndex < 0) startIndex = 0;
            if (startIndex >= totalLen || length <= 0) return result;
            int clamped = Math.Min(length, totalLen - startIndex);
            Append(ref result, str.GetUnsafePtr() + startIndex, clamped);
            return result;
        }

        public static NativeText Substring(this ref NativeText str, int startIndex)
            => Substring(ref str, startIndex, str.Length - startIndex, str.m_Data->m_UntypedListData.Allocator);

        public static NativeText Substring(this ref NativeText str, int startIndex, int length)
            => Substring(ref str, startIndex, length, str.m_Data->m_UntypedListData.Allocator);

        public static NativeText Substring(this ref NativeText str, int startIndex, AllocatorManager.AllocatorHandle allocator)
            => Substring(ref str, startIndex, str.Length - startIndex, allocator);

        public static NativeText Substring(this ref NativeText str, int startIndex, int length, AllocatorManager.AllocatorHandle allocator)
        {
            int totalLen = str.Length;
            if (startIndex < 0) startIndex = 0;
            int clamped = startIndex >= totalLen || length <= 0 ? 0 : Math.Min(length, totalLen - startIndex);
            var res = new NativeText(clamped, allocator);
            if (clamped > 0)
                Append(ref res, str.GetUnsafePtr() + startIndex, clamped);
            return res;
        }

        public static T ToLowerAscii<T>(this ref T fs) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            T res = fs;
            byte* p = res.GetUnsafePtr();
            int len = res.Length;
            for (int i = 0; i < len; i++)
                if (p[i] >= 'A' && p[i] <= 'Z') p[i] = (byte)(p[i] + 32);
            return res;
        }

        public static NativeText ToLowerAscii(this ref NativeText fs, AllocatorManager.AllocatorHandle allocator)
        {
            var res = new NativeText(fs.Length, allocator);
            Append(ref res, fs.GetUnsafePtr(), fs.Length);
            byte* p = res.GetUnsafePtr();
            for (int i = 0; i < res.Length; i++) if (p[i] >= 'A' && p[i] <= 'Z') p[i] = (byte)(p[i] + 32);
            return res;
        }

        public static UnsafeText ToLowerAscii(this ref UnsafeText fs, AllocatorManager.AllocatorHandle allocator)
        {
            var res = new UnsafeText(fs.Length, allocator);
            Append(ref res, fs.GetUnsafePtr(), fs.Length);
            byte* p = res.GetUnsafePtr();
            for (int i = 0; i < res.Length; i++) if (p[i] >= 'A' && p[i] <= 'Z') p[i] = (byte)(p[i] + 32);
            return res;
        }

        public static T ToUpperAscii<T>(this ref T fs) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            T res = fs;
            byte* p = res.GetUnsafePtr();
            int len = res.Length;
            for (int i = 0; i < len; i++)
                if (p[i] >= 'a' && p[i] <= 'z') p[i] = (byte)(p[i] - 32);
            return res;
        }

        public static NativeText ToUpperAscii(this ref NativeText fs, AllocatorManager.AllocatorHandle allocator)
        {
            var res = new NativeText(fs.Length, allocator);
            Append(ref res, fs.GetUnsafePtr(), fs.Length);
            byte* p = res.GetUnsafePtr();
            for (int i = 0; i < res.Length; i++) if (p[i] >= 'a' && p[i] <= 'z') p[i] = (byte)(p[i] - 32);
            return res;
        }

        public static UnsafeText ToUpperAscii(this ref UnsafeText fs, AllocatorManager.AllocatorHandle allocator)
        {
            var res = new UnsafeText(fs.Length, allocator);
            Append(ref res, fs.GetUnsafePtr(), fs.Length);
            byte* p = res.GetUnsafePtr();
            for (int i = 0; i < res.Length; i++) if (p[i] >= 'a' && p[i] <= 'z') p[i] = (byte)(p[i] - 32);
            return res;
        }

        private static bool IsTrimRune(Unicode.Rune r, ReadOnlySpan<Unicode.Rune> trimRunes, bool defaultWs)
        {
            if (defaultWs) return r.value == ' ' || r.value == '\t' || r.value == '\r' || r.value == '\n';
            for (int i = 0; i < trimRunes.Length; i++) if (trimRunes[i] == r) return true;
            return false;
        }

        private static void ComputeTrimBounds(byte* ptr, int len, ReadOnlySpan<Unicode.Rune> trimRunes, bool defaultWs, bool trimStart, bool trimEnd, out int start, out int end)
        {
            start = 0;
            end = len;
            if (trimStart)
            {
                while (start < end)
                {
                    int next = start;
                    Unicode.Utf8ToUcs(out var r, ptr, ref next, end);
                    if (!IsTrimRune(r, trimRunes, defaultWs)) break;
                    start = next;
                }
            }
            if (trimEnd)
            {
                while (end > start)
                {
                    int prev = end - 1;
                    while (prev > start && !Unicode.NotTrailer(ptr[prev])) prev--;
                    int tmp = prev;
                    Unicode.Utf8ToUcs(out var r, ptr, ref tmp, end);
                    if (!IsTrimRune(r, trimRunes, defaultWs)) break;
                    end = prev;
                }
            }
        }

        public static T TrimStart<T>(this ref T fs) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ComputeTrimBounds(fs.GetUnsafePtr(), fs.Length, default, true, true, false, out int s, out int e);
            return Substring(ref fs, s, e - s);
        }
        public static T TrimStart<T>(this ref T fs, ReadOnlySpan<Unicode.Rune> trimRunes) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ComputeTrimBounds(fs.GetUnsafePtr(), fs.Length, trimRunes, false, true, false, out int s, out int e);
            return Substring(ref fs, s, e - s);
        }
        public static T TrimEnd<T>(this ref T fs) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ComputeTrimBounds(fs.GetUnsafePtr(), fs.Length, default, true, false, true, out int s, out int e);
            return Substring(ref fs, s, e - s);
        }
        public static T TrimEnd<T>(this ref T fs, ReadOnlySpan<Unicode.Rune> trimRunes) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ComputeTrimBounds(fs.GetUnsafePtr(), fs.Length, trimRunes, false, false, true, out int s, out int e);
            return Substring(ref fs, s, e - s);
        }
        public static T Trim<T>(this ref T fs) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ComputeTrimBounds(fs.GetUnsafePtr(), fs.Length, default, true, true, true, out int s, out int e);
            return Substring(ref fs, s, e - s);
        }
        public static T Trim<T>(this ref T fs, ReadOnlySpan<Unicode.Rune> trimRunes) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ComputeTrimBounds(fs.GetUnsafePtr(), fs.Length, trimRunes, false, true, true, out int s, out int e);
            return Substring(ref fs, s, e - s);
        }

        public static NativeText TrimStart(this ref NativeText fs, AllocatorManager.AllocatorHandle allocator)
        { ComputeTrimBounds(fs.GetUnsafePtr(), fs.Length, default, true, true, false, out int s, out int e); return Substring(ref fs, s, e - s, allocator); }
        public static NativeText TrimStart(this ref NativeText fs, AllocatorManager.AllocatorHandle allocator, ReadOnlySpan<Unicode.Rune> trimRunes)
        { ComputeTrimBounds(fs.GetUnsafePtr(), fs.Length, trimRunes, false, true, false, out int s, out int e); return Substring(ref fs, s, e - s, allocator); }
        public static NativeText TrimEnd(this ref NativeText fs, AllocatorManager.AllocatorHandle allocator)
        { ComputeTrimBounds(fs.GetUnsafePtr(), fs.Length, default, true, false, true, out int s, out int e); return Substring(ref fs, s, e - s, allocator); }
        public static NativeText TrimEnd(this ref NativeText fs, AllocatorManager.AllocatorHandle allocator, ReadOnlySpan<Unicode.Rune> trimRunes)
        { ComputeTrimBounds(fs.GetUnsafePtr(), fs.Length, trimRunes, false, false, true, out int s, out int e); return Substring(ref fs, s, e - s, allocator); }
        public static NativeText Trim(this ref NativeText fs, AllocatorManager.AllocatorHandle allocator)
        { ComputeTrimBounds(fs.GetUnsafePtr(), fs.Length, default, true, true, true, out int s, out int e); return Substring(ref fs, s, e - s, allocator); }
        public static NativeText Trim(this ref NativeText fs, AllocatorManager.AllocatorHandle allocator, ReadOnlySpan<Unicode.Rune> trimRunes)
        { ComputeTrimBounds(fs.GetUnsafePtr(), fs.Length, trimRunes, false, true, true, out int s, out int e); return Substring(ref fs, s, e - s, allocator); }

        public static UnsafeText TrimStart(this ref UnsafeText fs, AllocatorManager.AllocatorHandle allocator)
        { ComputeTrimBounds(fs.GetUnsafePtr(), fs.Length, default, true, true, false, out int s, out int e); var r = new UnsafeText(e - s, allocator); Append(ref r, fs.GetUnsafePtr() + s, e - s); return r; }
        public static UnsafeText TrimStart(this ref UnsafeText fs, AllocatorManager.AllocatorHandle allocator, ReadOnlySpan<Unicode.Rune> trimRunes)
        { ComputeTrimBounds(fs.GetUnsafePtr(), fs.Length, trimRunes, false, true, false, out int s, out int e); var r = new UnsafeText(e - s, allocator); Append(ref r, fs.GetUnsafePtr() + s, e - s); return r; }
        public static UnsafeText TrimEnd(this ref UnsafeText fs, AllocatorManager.AllocatorHandle allocator)
        { ComputeTrimBounds(fs.GetUnsafePtr(), fs.Length, default, true, false, true, out int s, out int e); var r = new UnsafeText(e - s, allocator); Append(ref r, fs.GetUnsafePtr() + s, e - s); return r; }
        public static UnsafeText TrimEnd(this ref UnsafeText fs, AllocatorManager.AllocatorHandle allocator, ReadOnlySpan<Unicode.Rune> trimRunes)
        { ComputeTrimBounds(fs.GetUnsafePtr(), fs.Length, trimRunes, false, false, true, out int s, out int e); var r = new UnsafeText(e - s, allocator); Append(ref r, fs.GetUnsafePtr() + s, e - s); return r; }
        public static UnsafeText Trim(this ref UnsafeText fs, AllocatorManager.AllocatorHandle allocator)
        { ComputeTrimBounds(fs.GetUnsafePtr(), fs.Length, default, true, true, true, out int s, out int e); var r = new UnsafeText(e - s, allocator); Append(ref r, fs.GetUnsafePtr() + s, e - s); return r; }
        public static UnsafeText Trim(this ref UnsafeText fs, AllocatorManager.AllocatorHandle allocator, ReadOnlySpan<Unicode.Rune> trimRunes)
        { ComputeTrimBounds(fs.GetUnsafePtr(), fs.Length, trimRunes, false, true, true, out int s, out int e); var r = new UnsafeText(e - s, allocator); Append(ref r, fs.GetUnsafePtr() + s, e - s); return r; }

        public static ParseError Parse<T>(this ref T fs, ref int offset, ref int output)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            byte* p = fs.GetUnsafePtr();
            int len = fs.Length;
            int i = offset;
            if (i < 0 || i >= len) return ParseError.Syntax;
            bool neg = false;
            if (p[i] == '-') { neg = true; i++; }
            else if (p[i] == '+') { i++; }
            if (i >= len || p[i] < '0' || p[i] > '9') return ParseError.Syntax;
            ulong acc = 0;
            ulong limit = neg ? 2147483648uL : 2147483647uL;
            while (i < len && p[i] >= '0' && p[i] <= '9')
            {
                acc = acc * 10uL + (ulong)(p[i] - '0');
                if (acc > limit) return ParseError.Overflow;
                i++;
            }
            offset = i;
            output = neg ? (acc == 2147483648uL ? int.MinValue : -(int)acc) : (int)acc;
            return ParseError.None;
        }

        public static ParseError Parse<T>(this ref T fs, ref int offset, ref uint output)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            byte* p = fs.GetUnsafePtr();
            int len = fs.Length;
            int i = offset;
            if (i < 0 || i >= len) return ParseError.Syntax;
            if (p[i] == '+') i++;
            if (i >= len || p[i] < '0' || p[i] > '9') return ParseError.Syntax;
            ulong acc = 0;
            while (i < len && p[i] >= '0' && p[i] <= '9')
            {
                acc = acc * 10uL + (ulong)(p[i] - '0');
                if (acc > uint.MaxValue) return ParseError.Overflow;
                i++;
            }
            offset = i;
            output = (uint)acc;
            return ParseError.None;
        }

        public static ParseError Parse<T>(this ref T fs, ref int offset, ref float output, char decimalSeparator = '.')
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            byte* p = fs.GetUnsafePtr();
            int len = fs.Length;
            int i = offset;
            if (i < 0 || i >= len) return ParseError.Syntax;

            byte* sepBytes = stackalloc byte[4];
            int sepLen = 0;
            if (Unicode.UcsToUtf8(sepBytes, ref sepLen, 4, (Unicode.Rune)decimalSeparator) != ConversionError.None)
                return ParseError.Syntax;

            Span<char> cbuf = stackalloc char[128];
            int ci = 0;

            // Optional leading sign
            if (p[i] == '-' || p[i] == '+')
            {
                cbuf[ci++] = (char)p[i++];
            }

            // Integer digits
            bool hasDigits = false;
            while (i < len && p[i] >= '0' && p[i] <= '9')
            {
                if (ci < cbuf.Length) cbuf[ci++] = (char)p[i];
                hasDigits = true;
                i++;
            }

            // Optional decimal separator + fractional digits
            if (i + sepLen <= len && UnsafeUtility.MemCmp(p + i, sepBytes, sepLen) == 0)
            {
                int sepPos = i;
                int sepCi = ci;
                if (ci < cbuf.Length) cbuf[ci++] = '.';
                i += sepLen;
                bool hasFracDigits = false;
                while (i < len && p[i] >= '0' && p[i] <= '9')
                {
                    if (ci < cbuf.Length) cbuf[ci++] = (char)p[i];
                    hasFracDigits = true;
                    i++;
                }
                if (!hasDigits && !hasFracDigits)
                {
                    i = sepPos;
                    ci = sepCi;
                    return ParseError.Syntax;
                }
                hasDigits = true;
            }

            if (!hasDigits) return ParseError.Syntax;

            // Optional exponent [eE][+-]?[0-9]+
            if (i < len && (p[i] == 'e' || p[i] == 'E'))
            {
                int expStart = i;
                int expCi = ci;
                if (ci < cbuf.Length) cbuf[ci++] = (char)p[i++];
                if (i < len && (p[i] == '+' || p[i] == '-'))
                {
                    if (ci < cbuf.Length) cbuf[ci++] = (char)p[i++];
                }
                bool hasExpDigits = false;
                while (i < len && p[i] >= '0' && p[i] <= '9')
                {
                    if (ci < cbuf.Length) cbuf[ci++] = (char)p[i];
                    hasExpDigits = true;
                    i++;
                }
                if (!hasExpDigits)
                {
                    // Roll back incomplete exponent
                    i = expStart;
                    ci = expCi;
                }
            }

            if (ci == 0) return ParseError.Syntax;
            if (!float.TryParse(cbuf.Slice(0, ci), NumberStyles.Float, CultureInfo.InvariantCulture, out float val))
                return ParseError.Syntax;
            if (float.IsInfinity(val)) return ParseError.Overflow;
            offset = i;
            output = val;
            return ParseError.None;
        }

        // Core AppendFormat engine over byte pointers (0 B GC alloc)
        internal static FormatError AppendFormatCore<T>(ref T dest, byte* fmt, int fmtLen, byte** argPtrs, int* argLens, int argCount)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            int oldLen = dest.Length;
            int i = 0;
            while (i < fmtLen)
            {
                byte b = fmt[i];
                if (b == (byte)'{')
                {
                    if (i + 1 < fmtLen && fmt[i + 1] == (byte)'{')
                    {
                        var err = AppendRawByte(ref dest, (byte)'{');
                        if (err != FormatError.None)
                        {
                            dest.TryResize(oldLen, NativeArrayOptions.UninitializedMemory);
                            return err;
                        }
                        i += 2;
                        continue;
                    }
                    int j = i + 1;
                    int argIdx = 0;
                    bool hasDigit = false;
                    while (j < fmtLen && fmt[j] >= '0' && fmt[j] <= '9')
                    {
                        if (argIdx > 1000000)
                        {
                            dest.TryResize(oldLen, NativeArrayOptions.UninitializedMemory);
                            return FormatError.BadFormatSpecifier;
                        }
                        argIdx = argIdx * 10 + (fmt[j] - '0');
                        hasDigit = true;
                        j++;
                    }
                    if (!hasDigit || j >= fmtLen || fmt[j] != (byte)'}' || argIdx >= argCount)
                    {
                        dest.TryResize(oldLen, NativeArrayOptions.UninitializedMemory);
                        return FormatError.BadFormatSpecifier;
                    }
                    var aerr = Append(ref dest, argPtrs[argIdx], argLens[argIdx]);
                    if (aerr != FormatError.None)
                    {
                        dest.TryResize(oldLen, NativeArrayOptions.UninitializedMemory);
                        return aerr;
                    }
                    i = j + 1;
                }
                else if (b == (byte)'}')
                {
                    if (i + 1 < fmtLen && fmt[i + 1] == (byte)'}')
                    {
                        var err = AppendRawByte(ref dest, (byte)'}');
                        if (err != FormatError.None)
                        {
                            dest.TryResize(oldLen, NativeArrayOptions.UninitializedMemory);
                            return err;
                        }
                        i += 2;
                    }
                    else
                    {
                        dest.TryResize(oldLen, NativeArrayOptions.UninitializedMemory);
                        return FormatError.BadFormatSpecifier;
                    }
                }
                else
                {
                    var err = AppendRawByte(ref dest, b);
                    if (err != FormatError.None)
                    {
                        dest.TryResize(oldLen, NativeArrayOptions.UninitializedMemory);
                        return err;
                    }
                    i++;
                }
            }
            return FormatError.None;
        }

        public static FormatError AppendFormat<T, U, T0>(this ref T dest, in U format, in T0 arg0)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where U : unmanaged, INativeList<byte>, IUTF8Bytes
            where T0 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref U f = ref UnsafeUtilityExtensions.AsRef(in format);
            ref T0 a0 = ref UnsafeUtilityExtensions.AsRef(in arg0);
            byte** p = stackalloc byte*[1] { a0.GetUnsafePtr() };
            int* l = stackalloc int[1] { a0.Length };
            return AppendFormatCore(ref dest, f.GetUnsafePtr(), f.Length, p, l, 1);
        }

        public static FormatError AppendFormat<T, U, T0, T1>(this ref T dest, in U format, in T0 arg0, in T1 arg1)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where U : unmanaged, INativeList<byte>, IUTF8Bytes
            where T0 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T1 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref U f = ref UnsafeUtilityExtensions.AsRef(in format);
            ref T0 a0 = ref UnsafeUtilityExtensions.AsRef(in arg0);
            ref T1 a1 = ref UnsafeUtilityExtensions.AsRef(in arg1);
            byte** p = stackalloc byte*[2] { a0.GetUnsafePtr(), a1.GetUnsafePtr() };
            int* l = stackalloc int[2] { a0.Length, a1.Length };
            return AppendFormatCore(ref dest, f.GetUnsafePtr(), f.Length, p, l, 2);
        }

        public static FormatError AppendFormat<T, U, T0, T1, T2>(this ref T dest, in U format, in T0 arg0, in T1 arg1, in T2 arg2)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where U : unmanaged, INativeList<byte>, IUTF8Bytes
            where T0 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T1 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T2 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref U f = ref UnsafeUtilityExtensions.AsRef(in format);
            ref T0 a0 = ref UnsafeUtilityExtensions.AsRef(in arg0);
            ref T1 a1 = ref UnsafeUtilityExtensions.AsRef(in arg1);
            ref T2 a2 = ref UnsafeUtilityExtensions.AsRef(in arg2);
            byte** p = stackalloc byte*[3] { a0.GetUnsafePtr(), a1.GetUnsafePtr(), a2.GetUnsafePtr() };
            int* l = stackalloc int[3] { a0.Length, a1.Length, a2.Length };
            return AppendFormatCore(ref dest, f.GetUnsafePtr(), f.Length, p, l, 3);
        }

        public static FormatError AppendFormat<T, U, T0, T1, T2, T3>(this ref T dest, in U format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where U : unmanaged, INativeList<byte>, IUTF8Bytes
            where T0 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T1 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T2 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T3 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref U f = ref UnsafeUtilityExtensions.AsRef(in format);
            ref T0 a0 = ref UnsafeUtilityExtensions.AsRef(in arg0);
            ref T1 a1 = ref UnsafeUtilityExtensions.AsRef(in arg1);
            ref T2 a2 = ref UnsafeUtilityExtensions.AsRef(in arg2);
            ref T3 a3 = ref UnsafeUtilityExtensions.AsRef(in arg3);
            byte** p = stackalloc byte*[4] { a0.GetUnsafePtr(), a1.GetUnsafePtr(), a2.GetUnsafePtr(), a3.GetUnsafePtr() };
            int* l = stackalloc int[4] { a0.Length, a1.Length, a2.Length, a3.Length };
            return AppendFormatCore(ref dest, f.GetUnsafePtr(), f.Length, p, l, 4);
        }

        public static FormatError AppendFormat<T, U, T0, T1, T2, T3, T4>(this ref T dest, in U format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3, in T4 arg4)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where U : unmanaged, INativeList<byte>, IUTF8Bytes
            where T0 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T1 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T2 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T3 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T4 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref U f = ref UnsafeUtilityExtensions.AsRef(in format);
            ref T0 a0 = ref UnsafeUtilityExtensions.AsRef(in arg0);
            ref T1 a1 = ref UnsafeUtilityExtensions.AsRef(in arg1);
            ref T2 a2 = ref UnsafeUtilityExtensions.AsRef(in arg2);
            ref T3 a3 = ref UnsafeUtilityExtensions.AsRef(in arg3);
            ref T4 a4 = ref UnsafeUtilityExtensions.AsRef(in arg4);
            byte** p = stackalloc byte*[5] { a0.GetUnsafePtr(), a1.GetUnsafePtr(), a2.GetUnsafePtr(), a3.GetUnsafePtr(), a4.GetUnsafePtr() };
            int* l = stackalloc int[5] { a0.Length, a1.Length, a2.Length, a3.Length, a4.Length };
            return AppendFormatCore(ref dest, f.GetUnsafePtr(), f.Length, p, l, 5);
        }

        public static FormatError AppendFormat<T, U, T0, T1, T2, T3, T4, T5>(this ref T dest, in U format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3, in T4 arg4, in T5 arg5)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where U : unmanaged, INativeList<byte>, IUTF8Bytes
            where T0 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T1 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T2 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T3 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T4 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T5 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref U f = ref UnsafeUtilityExtensions.AsRef(in format);
            ref T0 a0 = ref UnsafeUtilityExtensions.AsRef(in arg0);
            ref T1 a1 = ref UnsafeUtilityExtensions.AsRef(in arg1);
            ref T2 a2 = ref UnsafeUtilityExtensions.AsRef(in arg2);
            ref T3 a3 = ref UnsafeUtilityExtensions.AsRef(in arg3);
            ref T4 a4 = ref UnsafeUtilityExtensions.AsRef(in arg4);
            ref T5 a5 = ref UnsafeUtilityExtensions.AsRef(in arg5);
            byte** p = stackalloc byte*[6] { a0.GetUnsafePtr(), a1.GetUnsafePtr(), a2.GetUnsafePtr(), a3.GetUnsafePtr(), a4.GetUnsafePtr(), a5.GetUnsafePtr() };
            int* l = stackalloc int[6] { a0.Length, a1.Length, a2.Length, a3.Length, a4.Length, a5.Length };
            return AppendFormatCore(ref dest, f.GetUnsafePtr(), f.Length, p, l, 6);
        }

        public static FormatError AppendFormat<T, U, T0, T1, T2, T3, T4, T5, T6>(this ref T dest, in U format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3, in T4 arg4, in T5 arg5, in T6 arg6)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where U : unmanaged, INativeList<byte>, IUTF8Bytes
            where T0 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T1 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T2 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T3 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T4 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T5 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T6 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref U f = ref UnsafeUtilityExtensions.AsRef(in format);
            ref T0 a0 = ref UnsafeUtilityExtensions.AsRef(in arg0);
            ref T1 a1 = ref UnsafeUtilityExtensions.AsRef(in arg1);
            ref T2 a2 = ref UnsafeUtilityExtensions.AsRef(in arg2);
            ref T3 a3 = ref UnsafeUtilityExtensions.AsRef(in arg3);
            ref T4 a4 = ref UnsafeUtilityExtensions.AsRef(in arg4);
            ref T5 a5 = ref UnsafeUtilityExtensions.AsRef(in arg5);
            ref T6 a6 = ref UnsafeUtilityExtensions.AsRef(in arg6);
            byte** p = stackalloc byte*[7] { a0.GetUnsafePtr(), a1.GetUnsafePtr(), a2.GetUnsafePtr(), a3.GetUnsafePtr(), a4.GetUnsafePtr(), a5.GetUnsafePtr(), a6.GetUnsafePtr() };
            int* l = stackalloc int[7] { a0.Length, a1.Length, a2.Length, a3.Length, a4.Length, a5.Length, a6.Length };
            return AppendFormatCore(ref dest, f.GetUnsafePtr(), f.Length, p, l, 7);
        }

        public static FormatError AppendFormat<T, U, T0, T1, T2, T3, T4, T5, T6, T7>(this ref T dest, in U format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3, in T4 arg4, in T5 arg5, in T6 arg6, in T7 arg7)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where U : unmanaged, INativeList<byte>, IUTF8Bytes
            where T0 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T1 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T2 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T3 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T4 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T5 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T6 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T7 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref U f = ref UnsafeUtilityExtensions.AsRef(in format);
            ref T0 a0 = ref UnsafeUtilityExtensions.AsRef(in arg0);
            ref T1 a1 = ref UnsafeUtilityExtensions.AsRef(in arg1);
            ref T2 a2 = ref UnsafeUtilityExtensions.AsRef(in arg2);
            ref T3 a3 = ref UnsafeUtilityExtensions.AsRef(in arg3);
            ref T4 a4 = ref UnsafeUtilityExtensions.AsRef(in arg4);
            ref T5 a5 = ref UnsafeUtilityExtensions.AsRef(in arg5);
            ref T6 a6 = ref UnsafeUtilityExtensions.AsRef(in arg6);
            ref T7 a7 = ref UnsafeUtilityExtensions.AsRef(in arg7);
            byte** p = stackalloc byte*[8] { a0.GetUnsafePtr(), a1.GetUnsafePtr(), a2.GetUnsafePtr(), a3.GetUnsafePtr(), a4.GetUnsafePtr(), a5.GetUnsafePtr(), a6.GetUnsafePtr(), a7.GetUnsafePtr() };
            int* l = stackalloc int[8] { a0.Length, a1.Length, a2.Length, a3.Length, a4.Length, a5.Length, a6.Length, a7.Length };
            return AppendFormatCore(ref dest, f.GetUnsafePtr(), f.Length, p, l, 8);
        }

        public static FormatError AppendFormat<T, U, T0, T1, T2, T3, T4, T5, T6, T7, T8>(this ref T dest, in U format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3, in T4 arg4, in T5 arg5, in T6 arg6, in T7 arg7, in T8 arg8)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where U : unmanaged, INativeList<byte>, IUTF8Bytes
            where T0 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T1 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T2 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T3 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T4 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T5 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T6 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T7 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T8 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref U f = ref UnsafeUtilityExtensions.AsRef(in format);
            ref T0 a0 = ref UnsafeUtilityExtensions.AsRef(in arg0);
            ref T1 a1 = ref UnsafeUtilityExtensions.AsRef(in arg1);
            ref T2 a2 = ref UnsafeUtilityExtensions.AsRef(in arg2);
            ref T3 a3 = ref UnsafeUtilityExtensions.AsRef(in arg3);
            ref T4 a4 = ref UnsafeUtilityExtensions.AsRef(in arg4);
            ref T5 a5 = ref UnsafeUtilityExtensions.AsRef(in arg5);
            ref T6 a6 = ref UnsafeUtilityExtensions.AsRef(in arg6);
            ref T7 a7 = ref UnsafeUtilityExtensions.AsRef(in arg7);
            ref T8 a8 = ref UnsafeUtilityExtensions.AsRef(in arg8);
            byte** p = stackalloc byte*[9] { a0.GetUnsafePtr(), a1.GetUnsafePtr(), a2.GetUnsafePtr(), a3.GetUnsafePtr(), a4.GetUnsafePtr(), a5.GetUnsafePtr(), a6.GetUnsafePtr(), a7.GetUnsafePtr(), a8.GetUnsafePtr() };
            int* l = stackalloc int[9] { a0.Length, a1.Length, a2.Length, a3.Length, a4.Length, a5.Length, a6.Length, a7.Length, a8.Length };
            return AppendFormatCore(ref dest, f.GetUnsafePtr(), f.Length, p, l, 9);
        }

        public static FormatError AppendFormat<T, U, T0, T1, T2, T3, T4, T5, T6, T7, T8, T9>(this ref T dest, in U format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3, in T4 arg4, in T5 arg5, in T6 arg6, in T7 arg7, in T8 arg8, in T9 arg9)
            where T : unmanaged, INativeList<byte>, IUTF8Bytes
            where U : unmanaged, INativeList<byte>, IUTF8Bytes
            where T0 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T1 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T2 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T3 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T4 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T5 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T6 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T7 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T8 : unmanaged, INativeList<byte>, IUTF8Bytes
            where T9 : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ref U f = ref UnsafeUtilityExtensions.AsRef(in format);
            ref T0 a0 = ref UnsafeUtilityExtensions.AsRef(in arg0);
            ref T1 a1 = ref UnsafeUtilityExtensions.AsRef(in arg1);
            ref T2 a2 = ref UnsafeUtilityExtensions.AsRef(in arg2);
            ref T3 a3 = ref UnsafeUtilityExtensions.AsRef(in arg3);
            ref T4 a4 = ref UnsafeUtilityExtensions.AsRef(in arg4);
            ref T5 a5 = ref UnsafeUtilityExtensions.AsRef(in arg5);
            ref T6 a6 = ref UnsafeUtilityExtensions.AsRef(in arg6);
            ref T7 a7 = ref UnsafeUtilityExtensions.AsRef(in arg7);
            ref T8 a8 = ref UnsafeUtilityExtensions.AsRef(in arg8);
            ref T9 a9 = ref UnsafeUtilityExtensions.AsRef(in arg9);
            byte** p = stackalloc byte*[10] { a0.GetUnsafePtr(), a1.GetUnsafePtr(), a2.GetUnsafePtr(), a3.GetUnsafePtr(), a4.GetUnsafePtr(), a5.GetUnsafePtr(), a6.GetUnsafePtr(), a7.GetUnsafePtr(), a8.GetUnsafePtr(), a9.GetUnsafePtr() };
            int* l = stackalloc int[10] { a0.Length, a1.Length, a2.Length, a3.Length, a4.Length, a5.Length, a6.Length, a7.Length, a8.Length, a9.Length };
            return AppendFormatCore(ref dest, f.GetUnsafePtr(), f.Length, p, l, 10);
        }
    }
}
