// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace Unity.Networking.Transport
{
    public enum NetworkFamily : int
    {
        Invalid = 0,
        Ipv4 = 2,
        Ipv6 = 23,
        Custom = 255
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    [Obsolete("NetworkEndPoint has been renamed to NetworkEndpoint. (UnityUpgradable) -> NetworkEndpoint", true)]
    public struct NetworkEndPoint
    {
    }

    [Obsolete("Use NetworkEndpoint instead.", true)]
    public struct NetworkInterfaceEndPoint : IEquatable<NetworkInterfaceEndPoint>
    {
        internal NetworkEndpoint m_Endpoint;

        public bool Equals(NetworkInterfaceEndPoint other)
        {
            return m_Endpoint.Equals(other.m_Endpoint);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct NetworkEndpoint : IEquatable<NetworkEndpoint>
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct TransferrableData
        {
            internal ushort family;
            internal ushort portNetworkOrder;
            internal fixed byte addressBytes[16];
        }

        public TransferrableData Transferrable;

        public static NetworkEndpoint LoopbackIpv4
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                NetworkEndpoint ep = default;
                ep.Transferrable.family = (ushort)NetworkFamily.Ipv4;
                ep.Transferrable.portNetworkOrder = 0;
                ep.Transferrable.addressBytes[0] = 127;
                ep.Transferrable.addressBytes[1] = 0;
                ep.Transferrable.addressBytes[2] = 0;
                ep.Transferrable.addressBytes[3] = 1;
                return ep;
            }
        }

        public static NetworkEndpoint AnyIpv4
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                NetworkEndpoint ep = default;
                ep.Transferrable.family = (ushort)NetworkFamily.Ipv4;
                ep.Transferrable.portNetworkOrder = 0;
                return ep;
            }
        }

        public static NetworkEndpoint LoopbackIpv6
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                NetworkEndpoint ep = default;
                ep.Transferrable.family = (ushort)NetworkFamily.Ipv6;
                ep.Transferrable.portNetworkOrder = 0;
                ep.Transferrable.addressBytes[15] = 1;
                return ep;
            }
        }

        public static NetworkEndpoint AnyIpv6
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                NetworkEndpoint ep = default;
                ep.Transferrable.family = (ushort)NetworkFamily.Ipv6;
                ep.Transferrable.portNetworkOrder = 0;
                return ep;
            }
        }

        public NetworkFamily Family
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (NetworkFamily)Transferrable.family;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Transferrable.family = (ushort)value;
        }

        public ushort Port
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => NetworkToHostOrder16(Transferrable.portNetworkOrder);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Transferrable.portNetworkOrder = HostToNetworkOrder16(value);
        }

        [Obsolete("Use Port instead, and use standard C# APIs to convert to/from network byte order.")]
        public ushort RawPort
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Transferrable.portNetworkOrder;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Transferrable.portNetworkOrder = value;
        }

        public int Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                NetworkFamily fam = Family;
                if (fam == NetworkFamily.Ipv4) return 16;
                if (fam == NetworkFamily.Ipv6) return 28;
                return 0;
            }
        }

        public bool IsValid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                NetworkFamily fam = Family;
                return fam == NetworkFamily.Ipv4 || fam == NetworkFamily.Ipv6;
            }
        }

        public bool IsLoopback
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                NetworkFamily fam = Family;
                if (fam == NetworkFamily.Ipv4)
                {
                    return Transferrable.addressBytes[0] == 127
                        && Transferrable.addressBytes[1] == 0
                        && Transferrable.addressBytes[2] == 0
                        && Transferrable.addressBytes[3] == 1;
                }
                if (fam == NetworkFamily.Ipv6)
                {
                    for (int i = 0; i < 15; i++)
                    {
                        if (Transferrable.addressBytes[i] != 0) return false;
                    }
                    return Transferrable.addressBytes[15] == 1;
                }
                return false;
            }
        }

        public bool IsAny
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                NetworkFamily fam = Family;
                if (fam == NetworkFamily.Ipv4)
                {
                    return Transferrable.addressBytes[0] == 0
                        && Transferrable.addressBytes[1] == 0
                        && Transferrable.addressBytes[2] == 0
                        && Transferrable.addressBytes[3] == 0;
                }
                if (fam == NetworkFamily.Ipv6)
                {
                    for (int i = 0; i < 16; i++)
                    {
                        if (Transferrable.addressBytes[i] != 0) return false;
                    }
                    return true;
                }
                return false;
            }
        }

        public string Address => ToFixedString().ToString();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public NetworkEndpoint WithPort(ushort port)
        {
            NetworkEndpoint copy = this;
            copy.Port = port;
            return copy;
        }

        public NativeArray<byte> GetRawAddressBytes()
        {
            NetworkFamily fam = Family;
            int len = fam == NetworkFamily.Ipv4 ? 4 : (fam == NetworkFamily.Ipv6 ? 16 : 0);
            var arr = new NativeArray<byte>(len, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            if (len > 0)
            {
                fixed (byte* src = Transferrable.addressBytes)
                {
                    UnsafeUtility.MemCpy(arr.GetUnsafePtr(), src, len);
                }
            }
            return arr;
        }

        public void SetRawAddressBytes(NativeArray<byte> bytes, NetworkFamily family = NetworkFamily.Ipv4)
        {
            Transferrable.family = (ushort)family;
            fixed (byte* dst = Transferrable.addressBytes)
            {
                UnsafeUtility.MemClear(dst, 16);
                int expected = family == NetworkFamily.Ipv4 ? 4 : (family == NetworkFamily.Ipv6 ? 16 : 0);
                if (expected == 0 || bytes.Length < expected)
                {
                    Transferrable.family = (ushort)NetworkFamily.Invalid;
                    return;
                }
                UnsafeUtility.MemCpy(dst, bytes.GetUnsafeReadOnlyPtr(), expected);
            }
        }

        public static NetworkEndpoint Parse(string address, ushort port, NetworkFamily family = NetworkFamily.Invalid)
        {
            TryParse(address, port, out NetworkEndpoint ep, family);
            return ep;
        }

        public static NetworkEndpoint Parse(FixedString128Bytes address, ushort port, NetworkFamily family = NetworkFamily.Invalid)
        {
            TryParse(address, port, out NetworkEndpoint ep, family);
            return ep;
        }

        public static bool TryParse(string address, ushort port, out NetworkEndpoint endpoint, NetworkFamily family = NetworkFamily.Invalid)
        {
            endpoint = default;
            if (string.IsNullOrEmpty(address))
                return false;

            int len = address.Length;
            if (len > 128)
                return false;

            byte* buf = stackalloc byte[128];
            for (int i = 0; i < len; i++)
            {
                char c = address[i];
                if (c > 127)
                    return false;
                buf[i] = (byte)c;
            }
            return TryParseUtf8(buf, len, port, out endpoint, family);
        }

        public static bool TryParse(FixedString128Bytes address, ushort port, out NetworkEndpoint endpoint, NetworkFamily family = NetworkFamily.Invalid)
        {
            endpoint = default;
            int len = address.Length;
            if (len <= 0)
                return false;
            return TryParseUtf8(address.GetUnsafePtr(), len, port, out endpoint, family);
        }

        private static bool TryParseUtf8(byte* ptr, int len, ushort port, out NetworkEndpoint endpoint, NetworkFamily family)
        {
            endpoint = default;
            if (ptr == null || len <= 0)
                return false;

            if (family == NetworkFamily.Invalid)
            {
                bool hasColon = false;
                for (int i = 0; i < len; i++)
                {
                    if (ptr[i] == (byte)':')
                    {
                        hasColon = true;
                        break;
                    }
                }
                family = hasColon ? NetworkFamily.Ipv6 : NetworkFamily.Ipv4;
            }

            if (family == NetworkFamily.Ipv4)
            {
                byte* bytes = stackalloc byte[4];
                if (!TryParseIpv4Utf8(ptr, len, bytes))
                    return false;
                endpoint.Transferrable.family = (ushort)NetworkFamily.Ipv4;
                endpoint.Port = port;
                for (int i = 0; i < 4; i++)
                    endpoint.Transferrable.addressBytes[i] = bytes[i];
                return true;
            }

            if (family == NetworkFamily.Ipv6)
            {
                byte* bytes = stackalloc byte[16];
                if (!TryParseIpv6Utf8(ptr, len, bytes))
                    return false;
                endpoint.Transferrable.family = (ushort)NetworkFamily.Ipv6;
                endpoint.Port = port;
                for (int i = 0; i < 16; i++)
                    endpoint.Transferrable.addressBytes[i] = bytes[i];
                return true;
            }

            return false;
        }

        private static bool TryParseIpv4Utf8(byte* ptr, int len, byte* outBytes)
        {
            int octetIdx = 0;
            int val = 0;
            int digits = 0;

            for (int i = 0; i < len; i++)
            {
                byte b = ptr[i];
                if (b >= (byte)'0' && b <= (byte)'9')
                {
                    if (digits > 0 && val == 0)
                        return false; // reject leading zeros like 01
                    val = val * 10 + (b - (byte)'0');
                    if (val > 255)
                        return false;
                    digits++;
                }
                else if (b == (byte)'.')
                {
                    if (digits == 0 || octetIdx >= 3)
                        return false;
                    outBytes[octetIdx++] = (byte)val;
                    val = 0;
                    digits = 0;
                }
                else
                {
                    return false;
                }
            }

            if (digits == 0 || octetIdx != 3)
                return false;
            outBytes[3] = (byte)val;
            return true;
        }

        private static bool TryParseIpv6Utf8(byte* ptr, int len, byte* outBytes)
        {
            int start = 0;
            int end = len;
            if (len >= 2 && ptr[0] == (byte)'[' && ptr[len - 1] == (byte)']')
            {
                start = 1;
                end = len - 1;
            }
            if (end <= start)
                return false;

            // Strip optional zone id (%...)
            for (int i = start; i < end; i++)
            {
                if (ptr[i] == (byte)'%')
                {
                    end = i;
                    break;
                }
            }

            ushort* head = stackalloc ushort[8];
            ushort* tail = stackalloc ushort[8];
            int headCount = 0;
            int tailCount = 0;
            bool seenDoubleColon = false;

            int pos = start;
            if (pos + 1 < end && ptr[pos] == (byte)':' && ptr[pos + 1] == (byte)':')
            {
                seenDoubleColon = true;
                pos += 2;
                if (pos == end)
                {
                    UnsafeUtility.MemClear(outBytes, 16);
                    return true;
                }
            }
            else if (ptr[pos] == (byte)':')
            {
                return false;
            }

            while (pos < end)
            {
                // Check for embedded IPv4 suffix (contains '.')
                int segEnd = pos;
                bool hasDot = false;
                while (segEnd < end && ptr[segEnd] != (byte)':')
                {
                    if (ptr[segEnd] == (byte)'.') hasDot = true;
                    segEnd++;
                }

                if (hasDot)
                {
                    if (segEnd != end)
                        return false;
                    byte* v4 = stackalloc byte[4];
                    if (!TryParseIpv4Utf8(ptr + pos, end - pos, v4))
                        return false;
                    ushort g0 = (ushort)((v4[0] << 8) | v4[1]);
                    ushort g1 = (ushort)((v4[2] << 8) | v4[3]);
                    if (!seenDoubleColon)
                    {
                        if (headCount + 2 > 8) return false;
                        head[headCount++] = g0;
                        head[headCount++] = g1;
                    }
                    else
                    {
                        if (headCount + tailCount + 2 > 7) return false;
                        tail[tailCount++] = g0;
                        tail[tailCount++] = g1;
                    }
                    pos = end;
                    break;
                }

                int digits = segEnd - pos;
                if (digits <= 0 || digits > 4)
                    return false;

                int groupVal = 0;
                for (int i = pos; i < segEnd; i++)
                {
                    int hex = HexVal(ptr[i]);
                    if (hex < 0) return false;
                    groupVal = (groupVal << 4) | hex;
                }

                if (!seenDoubleColon)
                {
                    if (headCount >= 8) return false;
                    head[headCount++] = (ushort)groupVal;
                }
                else
                {
                    if (headCount + tailCount >= 7) return false;
                    tail[tailCount++] = (ushort)groupVal;
                }

                pos = segEnd;
                if (pos < end)
                {
                    // Must be ':'
                    pos++;
                    if (pos == end)
                        return false; // trailing single ':'
                    if (ptr[pos] == (byte)':')
                    {
                        if (seenDoubleColon)
                            return false;
                        seenDoubleColon = true;
                        pos++;
                    }
                }
            }

            if (!seenDoubleColon && headCount != 8)
                return false;
            if (seenDoubleColon && headCount + tailCount > 7)
                return false;

            UnsafeUtility.MemClear(outBytes, 16);
            for (int i = 0; i < headCount; i++)
            {
                outBytes[i * 2] = (byte)(head[i] >> 8);
                outBytes[i * 2 + 1] = (byte)(head[i] & 0xFF);
            }
            int tailStart = 8 - tailCount;
            for (int i = 0; i < tailCount; i++)
            {
                outBytes[(tailStart + i) * 2] = (byte)(tail[i] >> 8);
                outBytes[(tailStart + i) * 2 + 1] = (byte)(tail[i] & 0xFF);
            }
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int HexVal(byte c)
        {
            if (c >= (byte)'0' && c <= (byte)'9') return c - (byte)'0';
            if (c >= (byte)'a' && c <= (byte)'f') return c - (byte)'a' + 10;
            if (c >= (byte)'A' && c <= (byte)'F') return c - (byte)'A' + 10;
            return -1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static byte HexChar(int nibble)
        {
            return (byte)(nibble < 10 ? ('0' + nibble) : ('a' + (nibble - 10)));
        }

        private static int WriteByteDecimal(byte* dst, int offset, byte value)
        {
            if (value >= 100)
            {
                dst[offset++] = (byte)('0' + (value / 100));
                dst[offset++] = (byte)('0' + ((value / 10) % 10));
                dst[offset++] = (byte)('0' + (value % 10));
            }
            else if (value >= 10)
            {
                dst[offset++] = (byte)('0' + (value / 10));
                dst[offset++] = (byte)('0' + (value % 10));
            }
            else
            {
                dst[offset++] = (byte)('0' + value);
            }
            return offset;
        }

        private static int WriteUShortDecimal(byte* dst, int offset, ushort value)
        {
            if (value == 0)
            {
                dst[offset++] = (byte)'0';
                return offset;
            }
            byte* tmp = stackalloc byte[5];
            int count = 0;
            while (value > 0)
            {
                tmp[count++] = (byte)('0' + (value % 10));
                value /= 10;
            }
            for (int i = count - 1; i >= 0; i--)
                dst[offset++] = tmp[i];
            return offset;
        }

        private int FormatToUtf8(byte* dst, bool includePort)
        {
            NetworkFamily fam = Family;
            int offset = 0;
            if (fam == NetworkFamily.Ipv4)
            {
                offset = WriteByteDecimal(dst, offset, Transferrable.addressBytes[0]);
                dst[offset++] = (byte)'.';
                offset = WriteByteDecimal(dst, offset, Transferrable.addressBytes[1]);
                dst[offset++] = (byte)'.';
                offset = WriteByteDecimal(dst, offset, Transferrable.addressBytes[2]);
                dst[offset++] = (byte)'.';
                offset = WriteByteDecimal(dst, offset, Transferrable.addressBytes[3]);
                if (includePort)
                {
                    dst[offset++] = (byte)':';
                    offset = WriteUShortDecimal(dst, offset, Port);
                }
                return offset;
            }
            if (fam == NetworkFamily.Ipv6)
            {
                dst[offset++] = (byte)'[';
                for (int g = 0; g < 8; g++)
                {
                    if (g > 0) dst[offset++] = (byte)':';
                    byte hi = Transferrable.addressBytes[g * 2];
                    byte lo = Transferrable.addressBytes[g * 2 + 1];
                    dst[offset++] = HexChar((hi >> 4) & 0xF);
                    dst[offset++] = HexChar(hi & 0xF);
                    dst[offset++] = HexChar((lo >> 4) & 0xF);
                    dst[offset++] = HexChar(lo & 0xF);
                }
                dst[offset++] = (byte)']';
                if (includePort)
                {
                    dst[offset++] = (byte)':';
                    offset = WriteUShortDecimal(dst, offset, Port);
                }
                return offset;
            }
            return 0;
        }

        public FixedString128Bytes ToFixedString()
        {
            FixedString128Bytes fs = default;
            int len = FormatToUtf8(fs.GetUnsafePtr(), includePort: true);
            fs.Length = len;
            return fs;
        }

        public FixedString512Bytes ToFixedString512Bytes()
        {
            FixedString512Bytes fs = default;
            int len = FormatToUtf8(fs.GetUnsafePtr(), includePort: true);
            fs.Length = len;
            return fs;
        }

        public FixedString512Bytes ToFixedStringNoPort()
        {
            FixedString512Bytes fs = default;
            int len = FormatToUtf8(fs.GetUnsafePtr(), includePort: false);
            fs.Length = len;
            return fs;
        }

        public override string ToString()
        {
            return ToFixedString().ToString();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(NetworkEndpoint other)
        {
            if (Transferrable.family != other.Transferrable.family)
                return false;
            if (Transferrable.portNetworkOrder != other.Transferrable.portNetworkOrder)
                return false;
            NetworkFamily fam = Family;
            if (fam == NetworkFamily.Ipv4)
            {
                return Transferrable.addressBytes[0] == other.Transferrable.addressBytes[0]
                    && Transferrable.addressBytes[1] == other.Transferrable.addressBytes[1]
                    && Transferrable.addressBytes[2] == other.Transferrable.addressBytes[2]
                    && Transferrable.addressBytes[3] == other.Transferrable.addressBytes[3];
            }
            if (fam == NetworkFamily.Ipv6)
            {
                for (int i = 0; i < 16; i++)
                {
                    if (Transferrable.addressBytes[i] != other.Transferrable.addressBytes[i])
                        return false;
                }
                return true;
            }
            return true;
        }

        public override bool Equals(object other)
        {
            return other is NetworkEndpoint ep && Equals(ep);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + Transferrable.family;
                hash = hash * 31 + Transferrable.portNetworkOrder;
                NetworkFamily fam = Family;
                int count = fam == NetworkFamily.Ipv4 ? 4 : (fam == NetworkFamily.Ipv6 ? 16 : 0);
                for (int i = 0; i < count; i++)
                    hash = hash * 31 + Transferrable.addressBytes[i];
                return hash;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(NetworkEndpoint lhs, NetworkEndpoint rhs) => lhs.Equals(rhs);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(NetworkEndpoint lhs, NetworkEndpoint rhs) => !lhs.Equals(rhs);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static ushort HostToNetworkOrder16(ushort v)
        {
            return BitConverter.IsLittleEndian ? (ushort)((v << 8) | (v >> 8)) : v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static ushort NetworkToHostOrder16(ushort v)
        {
            return BitConverter.IsLittleEndian ? (ushort)((v << 8) | (v >> 8)) : v;
        }
    }
}
