using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Unity.Mathematics;

namespace Unity.Collections
{
    internal static class BitMath
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int PopCount(uint x) => math.countbits(x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int PopCount(ulong x) => math.countbits(x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int LeadingZeroCount(uint x) => math.lzcnt(x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int LeadingZeroCount(ulong x) => math.lzcnt(x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int TrailingZeroCount(uint x) => math.tzcnt(x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int TrailingZeroCount(ulong x) => math.tzcnt(x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint RotateLeft(uint x, int r) => (x << r) | (x >> (32 - r));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong RotateLeft(ulong x, int r) => (x << r) | (x >> (64 - r));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ushort Swap16(ushort x) => (ushort)((x >> 8) | (x << 8));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static short Swap16(short x) => (short)Swap16((ushort)x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint Swap32(uint x)
            => ((x & 0x000000FFu) << 24) | ((x & 0x0000FF00u) << 8) | ((x & 0x00FF0000u) >> 8) | ((x & 0xFF000000u) >> 24);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Swap32(int x) => (int)Swap32((uint)x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong Swap64(ulong x)
            => ((ulong)Swap32((uint)x) << 32) | Swap32((uint)(x >> 32));
    }

    public struct BitField32
    {
        public uint Value;

        public BitField32(uint initialValue = 0u)
        {
            Value = initialValue;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() => Value = 0u;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetBits(int pos, bool value)
        {
            CheckPos(pos);
            uint mask = 1u << pos;
            Value = value ? (Value | mask) : (Value & ~mask);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetBits(int pos, bool value, int numBits)
        {
            CheckRange(pos, numBits);
            uint mask = MakeMask(pos, numBits);
            Value = value ? (Value | mask) : (Value & ~mask);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint GetBits(int pos, int numBits = 1)
        {
            CheckRange(pos, numBits);
            uint mask = numBits >= 32 ? uint.MaxValue : ((1u << numBits) - 1u);
            return (Value >> pos) & mask;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsSet(int pos)
        {
            CheckPos(pos);
            return (Value & (1u << pos)) != 0u;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TestNone(int pos, int numBits = 1)
        {
            CheckRange(pos, numBits);
            return (Value & MakeMask(pos, numBits)) == 0u;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TestAny(int pos, int numBits = 1)
        {
            CheckRange(pos, numBits);
            return (Value & MakeMask(pos, numBits)) != 0u;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TestAll(int pos, int numBits = 1)
        {
            CheckRange(pos, numBits);
            uint mask = MakeMask(pos, numBits);
            return (Value & mask) == mask;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CountBits() => BitMath.PopCount(Value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CountLeadingZeros() => BitMath.LeadingZeroCount(Value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CountTrailingZeros() => BitMath.TrailingZeroCount(Value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static uint MakeMask(int pos, int numBits)
        {
            if (numBits <= 0) return 0u;
            uint low = numBits >= 32 ? uint.MaxValue : ((1u << numBits) - 1u);
            return low << pos;
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        private static void CheckPos(int pos)
        {
            if ((uint)pos >= 32u)
                throw new ArgumentOutOfRangeException(nameof(pos), $"Bit position {pos} out of range [0, 31].");
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        private static void CheckRange(int pos, int numBits)
        {
            if (pos < 0 || numBits < 1 || pos + numBits > 32)
                throw new ArgumentOutOfRangeException(nameof(pos), $"Bit range [{pos}, {pos + numBits}) out of range [0, 32).");
        }
    }

    public struct BitField64
    {
        public ulong Value;

        public BitField64(ulong initialValue = 0uL)
        {
            Value = initialValue;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() => Value = 0uL;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetBits(int pos, bool value)
        {
            CheckPos(pos);
            ulong mask = 1uL << pos;
            Value = value ? (Value | mask) : (Value & ~mask);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetBits(int pos, bool value, int numBits = 1)
        {
            CheckRange(pos, numBits);
            ulong mask = MakeMask(pos, numBits);
            Value = value ? (Value | mask) : (Value & ~mask);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ulong GetBits(int pos, int numBits = 1)
        {
            CheckRange(pos, numBits);
            ulong mask = numBits >= 64 ? ulong.MaxValue : ((1uL << numBits) - 1uL);
            return (Value >> pos) & mask;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsSet(int pos)
        {
            CheckPos(pos);
            return (Value & (1uL << pos)) != 0uL;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TestNone(int pos, int numBits = 1)
        {
            CheckRange(pos, numBits);
            return (Value & MakeMask(pos, numBits)) == 0uL;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TestAny(int pos, int numBits = 1)
        {
            CheckRange(pos, numBits);
            return (Value & MakeMask(pos, numBits)) != 0uL;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TestAll(int pos, int numBits = 1)
        {
            CheckRange(pos, numBits);
            ulong mask = MakeMask(pos, numBits);
            return (Value & mask) == mask;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CountBits() => BitMath.PopCount(Value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CountLeadingZeros() => BitMath.LeadingZeroCount(Value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CountTrailingZeros() => BitMath.TrailingZeroCount(Value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong MakeMask(int pos, int numBits)
        {
            if (numBits <= 0) return 0uL;
            ulong low = numBits >= 64 ? ulong.MaxValue : ((1uL << numBits) - 1uL);
            return low << pos;
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        private static void CheckPos(int pos)
        {
            if ((uint)pos >= 64u)
                throw new ArgumentOutOfRangeException(nameof(pos), $"Bit position {pos} out of range [0, 63].");
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        private static void CheckRange(int pos, int numBits)
        {
            if (pos < 0 || numBits < 1 || pos + numBits > 64)
                throw new ArgumentOutOfRangeException(nameof(pos), $"Bit range [{pos}, {pos + numBits}) out of range [0, 64).");
        }
    }
}
