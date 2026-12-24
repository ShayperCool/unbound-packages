// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Unity.Burst.Intrinsics
{

    [StructLayout(LayoutKind.Explicit, Size = 8)]
    public struct v64
    {
        [FieldOffset(0)] public byte Byte0;
        [FieldOffset(1)] public byte Byte1;
        [FieldOffset(2)] public byte Byte2;
        [FieldOffset(3)] public byte Byte3;
        [FieldOffset(4)] public byte Byte4;
        [FieldOffset(5)] public byte Byte5;
        [FieldOffset(6)] public byte Byte6;
        [FieldOffset(7)] public byte Byte7;

        [FieldOffset(0)] public sbyte SByte0;
        [FieldOffset(1)] public sbyte SByte1;
        [FieldOffset(2)] public sbyte SByte2;
        [FieldOffset(3)] public sbyte SByte3;
        [FieldOffset(4)] public sbyte SByte4;
        [FieldOffset(5)] public sbyte SByte5;
        [FieldOffset(6)] public sbyte SByte6;
        [FieldOffset(7)] public sbyte SByte7;

        [FieldOffset(0)] public ushort UShort0;
        [FieldOffset(2)] public ushort UShort1;
        [FieldOffset(4)] public ushort UShort2;
        [FieldOffset(6)] public ushort UShort3;

        [FieldOffset(0)] public short SShort0;
        [FieldOffset(2)] public short SShort1;
        [FieldOffset(4)] public short SShort2;
        [FieldOffset(6)] public short SShort3;

        [FieldOffset(0)] public uint UInt0;
        [FieldOffset(4)] public uint UInt1;

        [FieldOffset(0)] public int SInt0;
        [FieldOffset(4)] public int SInt1;

        [FieldOffset(0)] public ulong ULong0;

        [FieldOffset(0)] public long SLong0;

        [FieldOffset(0)] public float Float0;
        [FieldOffset(4)] public float Float1;

        [FieldOffset(0)] public double Double0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public v64(byte b)
        {
            this = default;
            ulong rep = 0x0101010101010101UL * (byte)b;
            ULong0 = rep;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public v64(byte a, byte b, byte c, byte d, byte e, byte f, byte g, byte h)
        {
            this = default;
            Byte0 = a;
            Byte1 = b;
            Byte2 = c;
            Byte3 = d;
            Byte4 = e;
            Byte5 = f;
            Byte6 = g;
            Byte7 = h;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public v64(sbyte b)
        {
            this = default;
            ulong rep = 0x0101010101010101UL * (byte)b;
            ULong0 = rep;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public v64(sbyte a, sbyte b, sbyte c, sbyte d, sbyte e, sbyte f, sbyte g, sbyte h)
        {
            this = default;
            SByte0 = a;
            SByte1 = b;
            SByte2 = c;
            SByte3 = d;
            SByte4 = e;
            SByte5 = f;
            SByte6 = g;
            SByte7 = h;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public v64(ushort v)
        {
            this = default;
            ulong rep = 0x0001000100010001UL * (ushort)v;
            ULong0 = rep;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public v64(ushort a, ushort b, ushort c, ushort d)
        {
            this = default;
            UShort0 = a;
            UShort1 = b;
            UShort2 = c;
            UShort3 = d;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public v64(short v)
        {
            this = default;
            ulong rep = 0x0001000100010001UL * (ushort)v;
            ULong0 = rep;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public v64(short a, short b, short c, short d)
        {
            this = default;
            SShort0 = a;
            SShort1 = b;
            SShort2 = c;
            SShort3 = d;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public v64(uint v)
        {
            this = default;
            ulong rep = ((ulong)(uint)v << 32) | (uint)v;
            ULong0 = rep;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public v64(uint a, uint b)
        {
            this = default;
            UInt0 = a;
            UInt1 = b;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public v64(int v)
        {
            this = default;
            ulong rep = ((ulong)(uint)v << 32) | (uint)v;
            ULong0 = rep;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public v64(int a, int b)
        {
            this = default;
            SInt0 = a;
            SInt1 = b;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public v64(ulong a)
        {
            this = default;
            ULong0 = a;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public v64(long a)
        {
            this = default;
            SLong0 = a;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public v64(float f)
        {
            this = default;
            Float0 = f;
            Float1 = f;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public v64(float a, float b)
        {
            this = default;
            Float0 = a;
            Float1 = b;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public v64(double a)
        {
            this = default;
            Double0 = a;
        }

    }
}
