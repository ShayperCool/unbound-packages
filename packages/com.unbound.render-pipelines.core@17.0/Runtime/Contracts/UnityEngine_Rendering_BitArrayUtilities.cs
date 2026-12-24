// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public static partial class BitArrayUtilities
    {
        public static bool Get8(uint index, byte data) => (data & (1 << (int)index)) != 0;
        public static bool Get16(uint index, ushort data) => (data & (1 << (int)index)) != 0;
        public static bool Get32(uint index, uint data) => (data & (1u << (int)index)) != 0;
        public static bool Get64(uint index, ulong data) => (data & (1UL << (int)index)) != 0;
        public static bool Get128(uint index, ulong data1, ulong data2) => index < 64u ? Get64(index, data1) : Get64(index - 64u, data2);
        public static bool Get256(uint index, ulong data1, ulong data2, ulong data3, ulong data4)
        {
            if (index < 64u) return Get64(index, data1);
            if (index < 128u) return Get64(index - 64u, data2);
            if (index < 192u) return Get64(index - 128u, data3);
            return Get64(index - 192u, data4);
        }

        public static void Set8(uint index, ref byte data, bool value)
        {
            byte mask = (byte)(1 << (int)index);
            data = value ? (byte)(data | mask) : (byte)(data & ~mask);
        }

        public static void Set16(uint index, ref ushort data, bool value)
        {
            ushort mask = (ushort)(1 << (int)index);
            data = value ? (ushort)(data | mask) : (ushort)(data & ~mask);
        }

        public static void Set32(uint index, ref uint data, bool value)
        {
            uint mask = 1u << (int)index;
            data = value ? (data | mask) : (data & ~mask);
        }

        public static void Set64(uint index, ref ulong data, bool value)
        {
            ulong mask = 1UL << (int)index;
            data = value ? (data | mask) : (data & ~mask);
        }

        public static void Set128(uint index, ref ulong data1, ref ulong data2, bool value)
        {
            if (index < 64u) Set64(index, ref data1, value);
            else Set64(index - 64u, ref data2, value);
        }

        public static void Set256(uint index, ref ulong data1, ref ulong data2, ref ulong data3, ref ulong data4, bool value)
        {
            if (index < 64u) Set64(index, ref data1, value);
            else if (index < 128u) Set64(index - 64u, ref data2, value);
            else if (index < 192u) Set64(index - 128u, ref data3, value);
            else Set64(index - 192u, ref data4, value);
        }
    }
}
