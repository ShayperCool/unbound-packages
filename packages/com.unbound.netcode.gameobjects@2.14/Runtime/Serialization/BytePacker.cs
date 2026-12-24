using System;
using System.Runtime.CompilerServices;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace Unity.Netcode
{
    public static class BytePacker
    {
        public const short BitPackedShortMax = 16383;
        public const short BitPackedShortMin = -16384;
        public const ushort BitPackedUshortMax = 32767;
        public const int BitPackedIntMax = 536870911;
        public const int BitPackedIntMin = -536870912;
        public const uint BitPackedUintMax = 1073741823u;
        public const long BitPackedLongMax = 1152921504606846975L;
        public const long BitPackedLongMin = -1152921504606846976L;
        public const ulong BitPackedULongMax = 2305843009213693951UL;

        public static void WriteValueBitPacked(FastBufferWriter writer, short value)
            => WriteValueBitPacked(writer, Arithmetic.ZigZagEncode(value));

        public static void WriteValueBitPacked(FastBufferWriter writer, int value)
            => WriteValueBitPacked(writer, Arithmetic.ZigZagEncode(value));

        public static void WriteValueBitPacked(FastBufferWriter writer, long value)
            => WriteValueBitPacked(writer, Arithmetic.ZigZagEncode(value));

        public static void WriteValueBitPacked(FastBufferWriter writer, ushort value)
            => WriteValueBitPacked(writer, (ulong)value);

        public static void WriteValueBitPacked(FastBufferWriter writer, uint value)
            => WriteValueBitPacked(writer, (ulong)value);

        public static unsafe void WriteValueBitPacked(FastBufferWriter writer, ulong value)
        {
            var h = writer.Handle;
            if (value <= 240UL)
            {
                if (!writer.TryBeginWrite(1)) throw new OverflowException("BytePacker overflow.");
                h->BufferPointer[h->Position] = (byte)value;
                h->Position += 1;
                if (h->Position > h->Length) h->Length = h->Position;
                return;
            }
            if (value <= 2287UL)
            {
                if (!writer.TryBeginWrite(2)) throw new OverflowException("BytePacker overflow.");
                ulong v = value - 240UL;
                byte* p = h->BufferPointer + h->Position;
                p[0] = (byte)((v >> 8) + 241UL);
                p[1] = (byte)(v & 0xFFUL);
                h->Position += 2;
                if (h->Position > h->Length) h->Length = h->Position;
                return;
            }
            if (value <= 67823UL)
            {
                if (!writer.TryBeginWrite(3)) throw new OverflowException("BytePacker overflow.");
                ulong v = value - 2288UL;
                byte* p = h->BufferPointer + h->Position;
                p[0] = 249;
                p[1] = (byte)((v >> 8) & 0xFFUL);
                p[2] = (byte)(v & 0xFFUL);
                h->Position += 3;
                if (h->Position > h->Length) h->Length = h->Position;
                return;
            }

            int byteCount;
            byte tag;
            if (value <= 0xFFFFFFUL) { tag = 250; byteCount = 3; }
            else if (value <= 0xFFFFFFFFUL) { tag = 251; byteCount = 4; }
            else if (value <= 0xFFFFFFFFFFUL) { tag = 252; byteCount = 5; }
            else if (value <= 0xFFFFFFFFFFFFUL) { tag = 253; byteCount = 6; }
            else if (value <= 0xFFFFFFFFFFFFFFUL) { tag = 254; byteCount = 7; }
            else { tag = 255; byteCount = 8; }

            int total = 1 + byteCount;
            if (!writer.TryBeginWrite(total)) throw new OverflowException("BytePacker overflow.");
            byte* dst = h->BufferPointer + h->Position;
            dst[0] = tag;
            switch (byteCount)
            {
                case 3:
                    dst[1] = (byte)value;
                    dst[2] = (byte)(value >> 8);
                    dst[3] = (byte)(value >> 16);
                    break;
                case 4:
                    *(uint*)(dst + 1) = (uint)value;
                    break;
                case 8:
                    *(ulong*)(dst + 1) = value;
                    break;
                default:
                    for (int i = 0; i < byteCount; i++)
                    {
                        dst[1 + i] = (byte)(value >> (i << 3));
                    }
                    break;
            }
            h->Position += total;
            if (h->Position > h->Length) h->Length = h->Position;
        }

        public static void WriteValuePacked(FastBufferWriter writer, bool value) => writer.WriteByteSafe(value ? (byte)1 : (byte)0);
        public static void WriteValuePacked(FastBufferWriter writer, byte value) => writer.WriteByteSafe(value);
        public static void WriteValuePacked(FastBufferWriter writer, sbyte value) => writer.WriteByteSafe((byte)value);
        public static void WriteValuePacked(FastBufferWriter writer, char c) => writer.WriteValueSafe(in c);
        public static void WriteValuePacked(FastBufferWriter writer, short value) => WriteValueBitPacked(writer, value);
        public static void WriteValuePacked(FastBufferWriter writer, ushort value) => WriteValueBitPacked(writer, value);
        public static void WriteValuePacked(FastBufferWriter writer, int value) => WriteValueBitPacked(writer, value);
        public static void WriteValuePacked(FastBufferWriter writer, uint value) => WriteValueBitPacked(writer, value);
        public static void WriteValuePacked(FastBufferWriter writer, long value) => WriteValueBitPacked(writer, value);
        public static void WriteValuePacked(FastBufferWriter writer, ulong value) => WriteValueBitPacked(writer, value);
        public static void WriteValuePacked(FastBufferWriter writer, float value) => writer.WriteValueSafe(in value);
        public static void WriteValuePacked(FastBufferWriter writer, double value) => writer.WriteValueSafe(in value);
        public static void WriteValuePacked(FastBufferWriter writer, string s) => writer.WriteValueSafe(s);
        public static void WriteValuePacked(FastBufferWriter writer, Color color) => writer.WriteValueSafe(in color);
        public static void WriteValuePacked(FastBufferWriter writer, Color32 color) => writer.WriteValueSafe(in color);
        public static void WriteValuePacked(FastBufferWriter writer, Vector2 vector2) => writer.WriteValueSafe(in vector2);
        public static void WriteValuePacked(FastBufferWriter writer, Vector3 vector3) => writer.WriteValueSafe(in vector3);
        public static void WriteValuePacked(FastBufferWriter writer, Vector4 vector4) => writer.WriteValueSafe(in vector4);
        public static void WriteValuePacked(FastBufferWriter writer, Quaternion rotation) => writer.WriteValueSafe(in rotation);
        public static void WriteValuePacked(FastBufferWriter writer, Pose pose) => writer.WriteValueSafe(in pose);
        public static void WriteValuePacked(FastBufferWriter writer, Ray ray) => writer.WriteValueSafe(in ray);
        public static void WriteValuePacked(FastBufferWriter writer, Ray2D ray2d) => writer.WriteValueSafe(in ray2d);

        public static unsafe void WriteValuePacked<TEnum>(FastBufferWriter writer, TEnum value) where TEnum : unmanaged, Enum
        {
            writer.WriteValueSafe(in value);
        }
    }

    public static class ByteUnpacker
    {
        public static void ReadValueBitPacked(FastBufferReader reader, out short value)
        {
            ReadValueBitPacked(reader, out ulong encoded);
            value = (short)Arithmetic.ZigZagDecode(encoded);
        }

        public static void ReadValueBitPacked(FastBufferReader reader, out int value)
        {
            ReadValueBitPacked(reader, out ulong encoded);
            value = (int)Arithmetic.ZigZagDecode(encoded);
        }

        public static void ReadValueBitPacked(FastBufferReader reader, out long value)
        {
            ReadValueBitPacked(reader, out ulong encoded);
            value = Arithmetic.ZigZagDecode(encoded);
        }

        public static void ReadValueBitPacked(FastBufferReader reader, out ushort value)
        {
            ReadValueBitPacked(reader, out ulong v);
            value = (ushort)v;
        }

        public static void ReadValueBitPacked(FastBufferReader reader, out uint value)
        {
            ReadValueBitPacked(reader, out ulong v);
            value = (uint)v;
        }

        public static unsafe void ReadValueBitPacked(FastBufferReader reader, out ulong value)
        {
            var h = reader.Handle;
            if (h == null || h->Position >= h->Length) throw new OverflowException("ByteUnpacker overflow.");
            byte* p = h->BufferPointer + h->Position;
            byte a0 = p[0];
            if (a0 <= 240)
            {
                h->Position += 1;
                h->AllowedReadMark = h->Position;
                value = a0;
                return;
            }
            if (a0 <= 248)
            {
                if (h->Position + 2 > h->Length) throw new OverflowException("ByteUnpacker overflow.");
                value = 240UL + 256UL * (ulong)(a0 - 241) + p[1];
                h->Position += 2;
                h->AllowedReadMark = h->Position;
                return;
            }
            if (a0 == 249)
            {
                if (h->Position + 3 > h->Length) throw new OverflowException("ByteUnpacker overflow.");
                value = 2288UL + 256UL * p[1] + p[2];
                h->Position += 3;
                h->AllowedReadMark = h->Position;
                return;
            }

            int byteCount = a0 - 247; // 250->3 .. 255->8
            int total = 1 + byteCount;
            if (h->Position + total > h->Length) throw new OverflowException("ByteUnpacker overflow.");
            ulong acc;
            switch (byteCount)
            {
                case 3:
                    acc = (ulong)p[1] | ((ulong)p[2] << 8) | ((ulong)p[3] << 16);
                    break;
                case 4:
                    acc = *(uint*)(p + 1);
                    break;
                case 8:
                    acc = *(ulong*)(p + 1);
                    break;
                default:
                    acc = 0UL;
                    for (int i = 0; i < byteCount; i++)
                    {
                        acc |= ((ulong)p[1 + i]) << (i << 3);
                    }
                    break;
            }
            h->Position += total;
            h->AllowedReadMark = h->Position;
            value = acc;
        }

        public static void ReadValuePacked(FastBufferReader reader, out bool value)
        {
            reader.ReadByteSafe(out byte b);
            value = b != 0;
        }

        public static void ReadValuePacked(FastBufferReader reader, out byte value) => reader.ReadByteSafe(out value);

        public static void ReadValuePacked(FastBufferReader reader, out sbyte value)
        {
            reader.ReadByteSafe(out byte b);
            value = (sbyte)b;
        }

        public static void ReadValuePacked(FastBufferReader reader, out char c) => reader.ReadValueSafe(out c);
        public static void ReadValuePacked(FastBufferReader reader, out short value) => ReadValueBitPacked(reader, out value);
        public static void ReadValuePacked(FastBufferReader reader, out ushort value) => ReadValueBitPacked(reader, out value);
        public static void ReadValuePacked(FastBufferReader reader, out int value) => ReadValueBitPacked(reader, out value);
        public static void ReadValuePacked(FastBufferReader reader, out uint value) => ReadValueBitPacked(reader, out value);
        public static void ReadValuePacked(FastBufferReader reader, out long value) => ReadValueBitPacked(reader, out value);
        public static void ReadValuePacked(FastBufferReader reader, out ulong value) => ReadValueBitPacked(reader, out value);
        public static void ReadValuePacked(FastBufferReader reader, out float value) => reader.ReadValueSafe(out value);
        public static void ReadValuePacked(FastBufferReader reader, out double value) => reader.ReadValueSafe(out value);
        public static void ReadValuePacked(FastBufferReader reader, out string s) => reader.ReadValueSafe(out s);
        public static void ReadValuePacked(FastBufferReader reader, out Color color) => reader.ReadValueSafe(out color);
        public static void ReadValuePacked(FastBufferReader reader, out Color32 color) => reader.ReadValueSafe(out color);
        public static void ReadValuePacked(FastBufferReader reader, out Vector2 vector2) => reader.ReadValueSafe(out vector2);
        public static void ReadValuePacked(FastBufferReader reader, out Vector3 vector3) => reader.ReadValueSafe(out vector3);
        public static void ReadValuePacked(FastBufferReader reader, out Vector4 vector4) => reader.ReadValueSafe(out vector4);
        public static void ReadValuePacked(FastBufferReader reader, out Quaternion rotation) => reader.ReadValueSafe(out rotation);
        public static void ReadValuePacked(FastBufferReader reader, out Pose pose) => reader.ReadValueSafe(out pose);
        public static void ReadValuePacked(FastBufferReader reader, out Ray ray) => reader.ReadValueSafe(out ray);
        public static void ReadValuePacked(FastBufferReader reader, out Ray2D ray2d) => reader.ReadValueSafe(out ray2d);

        public static void ReadValuePacked<TEnum>(FastBufferReader reader, out TEnum value) where TEnum : unmanaged, Enum
        {
            reader.ReadValueSafe(out value);
        }
    }
}
