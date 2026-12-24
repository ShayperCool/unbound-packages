// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Networking.Transport.Error;

namespace Unity.Networking.Transport
{
    internal static unsafe class PosixUdpSocket
    {
        private static readonly bool s_IsLinux = RuntimeInformation.IsOSPlatform(OSPlatform.Linux);
        private static readonly bool s_IsOsx = RuntimeInformation.IsOSPlatform(OSPlatform.OSX);
        public static readonly bool IsSupported = s_IsLinux || s_IsOsx;

        private const int AF_INET = 2;
        private static readonly int AF_INET6 = s_IsOsx ? 30 : 10;
        private const int SOCK_DGRAM = 2;
        private const int IPPROTO_UDP = 17;

        private const int F_GETFL = 3;
        private const int F_SETFL = 4;
        private static readonly int O_NONBLOCK = s_IsOsx ? 0x0004 : 0x0800;
        private static readonly int MSG_DONTWAIT = s_IsOsx ? 0x80 : 0x40;

        private static readonly int SOL_SOCKET = s_IsOsx ? 0xFFFF : 1;
        private static readonly int SO_SNDBUF = s_IsOsx ? 0x1001 : 7;
        private static readonly int SO_RCVBUF = s_IsOsx ? 0x1002 : 8;

        private static readonly int EAGAIN = s_IsOsx ? 35 : 11;
        private static readonly int EWOULDBLOCK = s_IsOsx ? 35 : 11;
        private static readonly int ECONNREFUSED = s_IsOsx ? 61 : 111;
        private const int EINTR = 4;

        [DllImport("libc", SetLastError = true)]
        private static extern int socket(int domain, int type, int protocol);

        [DllImport("libc", SetLastError = true)]
        private static extern int bind(int sockfd, byte* addr, uint addrlen);

        [DllImport("libc", SetLastError = true)]
        private static extern int getsockname(int sockfd, byte* addr, uint* addrlen);

        [DllImport("libc", SetLastError = true)]
        private static extern int fcntl(int fd, int cmd, int arg);

        [DllImport("libc", SetLastError = true)]
        private static extern int setsockopt(int sockfd, int level, int optname, void* optval, uint optlen);

        [DllImport("libc", SetLastError = true)]
        private static extern nint sendto(int sockfd, void* buf, nuint len, int flags, byte* destAddr, uint addrlen);

        [DllImport("libc", SetLastError = true)]
        private static extern nint recvfrom(int sockfd, void* buf, nuint len, int flags, byte* srcAddr, uint* addrlen);

        [DllImport("libc", SetLastError = true)]
        private static extern int close(int fd);

        public static int OpenAndBind(NetworkEndpoint endpoint, out int fd, out NetworkEndpoint boundEndpoint)
        {
            fd = -1;
            boundEndpoint = default;
            if (!endpoint.IsValid)
                return (int)StatusCode.NetworkArgumentMismatch;

            int domain = endpoint.Family == NetworkFamily.Ipv6 ? AF_INET6 : AF_INET;
            int s = socket(domain, SOCK_DGRAM, IPPROTO_UDP);
            if (s < 0)
                return (int)StatusCode.NetworkSocketError;

            int flags = fcntl(s, F_GETFL, 0);
            if (flags >= 0)
                fcntl(s, F_SETFL, flags | O_NONBLOCK);

            int bufSize = 1024 * 1024;
            setsockopt(s, SOL_SOCKET, SO_RCVBUF, &bufSize, sizeof(int));
            setsockopt(s, SOL_SOCKET, SO_SNDBUF, &bufSize, sizeof(int));

            byte* addrBuf = stackalloc byte[32];
            uint addrLen = EncodeSockAddr(ref endpoint, addrBuf);
            if (addrLen == 0 || bind(s, addrBuf, addrLen) != 0)
            {
                close(s);
                return (int)StatusCode.NetworkSocketError;
            }

            byte* outBuf = stackalloc byte[32];
            uint outLen = 32;
            if (getsockname(s, outBuf, &outLen) == 0)
            {
                DecodeSockAddr(outBuf, outLen, out boundEndpoint);
            }
            else
            {
                boundEndpoint = endpoint;
            }

            fd = s;
            return (int)StatusCode.Success;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void CloseSocket(ref int fd)
        {
            if (fd >= 0)
            {
                close(fd);
                fd = -1;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int SendTo(int fd, void* data, int length, ref NetworkEndpoint destination)
        {
            if (fd < 0 || data == null || length <= 0)
                return 0;
            byte* addrBuf = stackalloc byte[32];
            uint addrLen = EncodeSockAddr(ref destination, addrBuf);
            if (addrLen == 0)
                return -1;
            nint sent = sendto(fd, data, (nuint)length, MSG_DONTWAIT, addrBuf, addrLen);
            return sent >= 0 ? (int)sent : -1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int ReceiveIntoQueue(int fd, ref PacketsQueue queue)
        {
            if (fd < 0 || !queue.IsCreated)
                return 0;

            byte* srcBuf = stackalloc byte[32];
            int errorCode = 0;

            while (queue.Count < queue.Capacity)
            {
                if (!queue.EnqueuePacket(out PacketProcessor proc))
                    break;

                uint srcLen = 32;
                int maxRead = proc.BytesAvailableAtEnd;
                nint received = recvfrom(fd, proc.GetUnsafePayloadPtr(), (nuint)maxRead, MSG_DONTWAIT, srcBuf, &srcLen);
                if (received > 0)
                {
                    proc.SetLengthDirect((int)received);
                    DecodeSockAddr(srcBuf, srcLen, out proc.EndpointRef);
                    continue;
                }

                queue.RollbackLastPacket();

                if (received == 0)
                    continue;

                int err = Marshal.GetLastWin32Error();
                if (err == EAGAIN || err == EWOULDBLOCK)
                    break;
                if (err == EINTR || err == ECONNREFUSED)
                    continue;

                errorCode = err;
                break;
            }

            return errorCode;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static uint EncodeSockAddr(ref NetworkEndpoint ep, byte* dst)
        {
            UnsafeUtility.MemClear(dst, 32);
            if (ep.Family == NetworkFamily.Ipv4)
            {
                if (s_IsOsx)
                {
                    dst[0] = 16; // sin_len
                    dst[1] = (byte)AF_INET;
                }
                else
                {
                    *(ushort*)dst = (ushort)AF_INET;
                }
                *(ushort*)(dst + 2) = ep.Transferrable.portNetworkOrder;
                dst[4] = ep.Transferrable.addressBytes[0];
                dst[5] = ep.Transferrable.addressBytes[1];
                dst[6] = ep.Transferrable.addressBytes[2];
                dst[7] = ep.Transferrable.addressBytes[3];
                return 16;
            }
            if (ep.Family == NetworkFamily.Ipv6)
            {
                if (s_IsOsx)
                {
                    dst[0] = 28; // sin6_len
                    dst[1] = (byte)AF_INET6;
                }
                else
                {
                    *(ushort*)dst = (ushort)AF_INET6;
                }
                *(ushort*)(dst + 2) = ep.Transferrable.portNetworkOrder;
                for (int i = 0; i < 16; i++)
                    dst[8 + i] = ep.Transferrable.addressBytes[i];
                return 28;
            }
            return 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void DecodeSockAddr(byte* src, uint len, out NetworkEndpoint ep)
        {
            ep = default;
            if (len < 16) return;
            int fam = s_IsOsx ? src[1] : *(ushort*)src;
            if (fam == AF_INET)
            {
                ep.Transferrable.family = (ushort)NetworkFamily.Ipv4;
                ep.Transferrable.portNetworkOrder = *(ushort*)(src + 2);
                ep.Transferrable.addressBytes[0] = src[4];
                ep.Transferrable.addressBytes[1] = src[5];
                ep.Transferrable.addressBytes[2] = src[6];
                ep.Transferrable.addressBytes[3] = src[7];
            }
            else if (fam == AF_INET6 && len >= 28)
            {
                ep.Transferrable.family = (ushort)NetworkFamily.Ipv6;
                ep.Transferrable.portNetworkOrder = *(ushort*)(src + 2);
                for (int i = 0; i < 16; i++)
                    ep.Transferrable.addressBytes[i] = src[8 + i];
            }
        }
    }

    internal static unsafe class ManagedUdpSocketFallback
    {
        private sealed class Slot
        {
            public Socket Socket;
            public byte[] SendBuf = new byte[65536];
            public byte[] RecvBuf = new byte[65536];
            public EndPoint RecvEp4 = new IPEndPoint(IPAddress.Any, 0);
            public EndPoint RecvEp6 = new IPEndPoint(IPAddress.IPv6Any, 0);
            public bool IsIpv6;
        }

        private static readonly object s_Lock = new object();
        private static Slot[] s_Slots = new Slot[64];

        public static int AllocateHandle()
        {
            lock (s_Lock)
            {
                for (int i = 1; i < s_Slots.Length; i++)
                {
                    if (s_Slots[i] == null)
                    {
                        s_Slots[i] = new Slot();
                        return i;
                    }
                }
                int oldLen = s_Slots.Length;
                Array.Resize(ref s_Slots, oldLen * 2);
                s_Slots[oldLen] = new Slot();
                return oldLen;
            }
        }

        public static void ReleaseHandle(int handle)
        {
            if (handle <= 0) return;
            Slot slot;
            lock (s_Lock)
            {
                if (handle >= s_Slots.Length) return;
                slot = s_Slots[handle];
                s_Slots[handle] = null;
            }
            if (slot?.Socket != null)
            {
                try { slot.Socket.Close(); } catch { }
                slot.Socket = null;
            }
        }

        public static int Bind(int handle, NetworkEndpoint endpoint, out NetworkEndpoint boundEndpoint)
        {
            boundEndpoint = default;
            Slot slot;
            lock (s_Lock)
            {
                slot = (handle > 0 && handle < s_Slots.Length) ? s_Slots[handle] : null;
            }
            if (slot == null || !endpoint.IsValid)
                return (int)StatusCode.NetworkArgumentMismatch;

            try
            {
                if (slot.Socket != null)
                {
                    try { slot.Socket.Close(); } catch { }
                    slot.Socket = null;
                }
                bool ipv6 = endpoint.Family == NetworkFamily.Ipv6;
                var sock = new Socket(ipv6 ? AddressFamily.InterNetworkV6 : AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                sock.Blocking = false;
                try { sock.ReceiveBufferSize = 1024 * 1024; sock.SendBufferSize = 1024 * 1024; } catch { }
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                {
                    try { sock.IOControl(-1744830452 /* SIO_UDP_CONNRESET */, new byte[] { 0 }, null); } catch { }
                }

                IPAddress ip = EndpointToIPAddress(ref endpoint);
                sock.Bind(new IPEndPoint(ip, endpoint.Port));
                slot.Socket = sock;
                slot.IsIpv6 = ipv6;

                if (sock.LocalEndPoint is IPEndPoint lep)
                    boundEndpoint = IPAddressToEndpoint(lep.Address, (ushort)lep.Port);
                else
                    boundEndpoint = endpoint;
                return (int)StatusCode.Success;
            }
            catch
            {
                return (int)StatusCode.NetworkSocketError;
            }
        }

        public static void SendQueue(int handle, ref PacketsQueue queue)
        {
            Slot slot;
            lock (s_Lock)
            {
                slot = (handle > 0 && handle < s_Slots.Length) ? s_Slots[handle] : null;
            }
            if (slot?.Socket == null || !queue.IsCreated) return;

            int count = queue.Count;
            for (int i = 0; i < count; i++)
            {
                var proc = queue[i];
                if (proc.IsDropped || proc.Length <= 0) continue;
                ref NetworkEndpoint ep = ref proc.EndpointRef;
                int len = proc.Length;
                if (len > slot.SendBuf.Length) len = slot.SendBuf.Length;
                fixed (byte* dst = slot.SendBuf)
                    UnsafeUtility.MemCpy(dst, proc.GetUnsafePayloadPtr(), len);
                var destEp = new IPEndPoint(EndpointToIPAddress(ref ep), ep.Port);
                try { slot.Socket.SendTo(slot.SendBuf, 0, len, SocketFlags.None, destEp); } catch { }
            }
        }

        public static int ReceiveQueue(int handle, ref PacketsQueue queue)
        {
            Slot slot;
            lock (s_Lock)
            {
                slot = (handle > 0 && handle < s_Slots.Length) ? s_Slots[handle] : null;
            }
            if (slot?.Socket == null || !queue.IsCreated) return 0;

            EndPoint remoteEp = slot.IsIpv6 ? slot.RecvEp6 : slot.RecvEp4;
            while (queue.Count < queue.Capacity)
            {
                if (!queue.EnqueuePacket(out PacketProcessor proc)) break;
                int maxRead = proc.BytesAvailableAtEnd;
                if (maxRead > slot.RecvBuf.Length) maxRead = slot.RecvBuf.Length;
                try
                {
                    int n = slot.Socket.ReceiveFrom(slot.RecvBuf, 0, maxRead, SocketFlags.None, ref remoteEp);
                    if (n > 0)
                    {
                        fixed (byte* src = slot.RecvBuf)
                            UnsafeUtility.MemCpy(proc.GetUnsafePayloadPtr(), src, n);
                        proc.SetLengthDirect(n);
                        if (remoteEp is IPEndPoint rep)
                            proc.EndpointRef = IPAddressToEndpoint(rep.Address, (ushort)rep.Port);
                        continue;
                    }
                    queue.RollbackLastPacket();
                }
                catch (SocketException se)
                {
                    queue.RollbackLastPacket();
                    if (se.SocketErrorCode == SocketError.WouldBlock) break;
                    if (se.SocketErrorCode == SocketError.ConnectionReset) continue;
                    return (int)se.SocketErrorCode;
                }
                catch
                {
                    queue.RollbackLastPacket();
                    break;
                }
            }
            return 0;
        }

        private static IPAddress EndpointToIPAddress(ref NetworkEndpoint ep)
        {
            int len = ep.Family == NetworkFamily.Ipv6 ? 16 : 4;
            byte[] bytes = new byte[len];
            for (int i = 0; i < len; i++) bytes[i] = ep.Transferrable.addressBytes[i];
            return new IPAddress(bytes);
        }

        private static NetworkEndpoint IPAddressToEndpoint(IPAddress addr, ushort port)
        {
            NetworkEndpoint ep = default;
            byte[] bytes = addr.GetAddressBytes();
            if (bytes.Length == 4)
            {
                ep.Family = NetworkFamily.Ipv4;
                for (int i = 0; i < 4; i++) ep.Transferrable.addressBytes[i] = bytes[i];
            }
            else if (bytes.Length == 16)
            {
                ep.Family = NetworkFamily.Ipv6;
                for (int i = 0; i < 16; i++) ep.Transferrable.addressBytes[i] = bytes[i];
            }
            ep.Port = port;
            return ep;
        }

        private static void WriteEndpointToSocketAddress(ref NetworkEndpoint ep, SocketAddress sa)
        {
            sa[2] = (byte)(ep.Transferrable.portNetworkOrder & 0xFF);
            sa[3] = (byte)((ep.Transferrable.portNetworkOrder >> 8) & 0xFF);
            if (ep.Family == NetworkFamily.Ipv4)
            {
                for (int i = 0; i < 4; i++) sa[4 + i] = ep.Transferrable.addressBytes[i];
            }
            else
            {
                for (int i = 0; i < 16; i++) sa[8 + i] = ep.Transferrable.addressBytes[i];
            }
        }

        private static void ReadEndpointFromSocketAddress(SocketAddress sa, out NetworkEndpoint ep)
        {
            ep = default;
            if (sa.Family == AddressFamily.InterNetwork)
            {
                ep.Transferrable.family = (ushort)NetworkFamily.Ipv4;
                ep.Transferrable.portNetworkOrder = (ushort)(sa[2] | (sa[3] << 8));
                for (int i = 0; i < 4; i++) ep.Transferrable.addressBytes[i] = sa[4 + i];
            }
            else if (sa.Family == AddressFamily.InterNetworkV6)
            {
                ep.Transferrable.family = (ushort)NetworkFamily.Ipv6;
                ep.Transferrable.portNetworkOrder = (ushort)(sa[2] | (sa[3] << 8));
                for (int i = 0; i < 16; i++) ep.Transferrable.addressBytes[i] = sa[8 + i];
            }
        }
    }

    [BurstCompile]
    public unsafe struct UDPNetworkInterface : INetworkInterface
    {
        internal struct UdpState
        {
            public int PosixFd;
            public int ManagedHandle;
            public NetworkEndpoint LocalEndpoint;
            public byte Bound;
            public byte Listening;
        }

        [NativeDisableUnsafePtrRestriction]
        internal UdpState* m_State;

        public NetworkEndpoint LocalEndpoint => m_State != null ? m_State->LocalEndpoint : default;

        public int Initialize(ref NetworkSettings settings, ref int packetPadding)
        {
            if (m_State == null)
            {
                m_State = (UdpState*)UnsafeUtility.Malloc(sizeof(UdpState), UnsafeUtility.AlignOf<UdpState>(), Allocator.Persistent);
                UnsafeUtility.MemClear(m_State, sizeof(UdpState));
                m_State->PosixFd = -1;
                m_State->ManagedHandle = 0;
            }
            return (int)StatusCode.Success;
        }

        public int Bind(NetworkEndpoint endpoint)
        {
            if (m_State == null)
            {
                int padding = 0;
                NetworkSettings empty = default;
                Initialize(ref empty, ref padding);
            }

            if (PosixUdpSocket.IsSupported)
            {
                PosixUdpSocket.CloseSocket(ref m_State->PosixFd);
                m_State->Bound = 0;
                m_State->Listening = 0;
                m_State->LocalEndpoint = default;
                int res = PosixUdpSocket.OpenAndBind(endpoint, out m_State->PosixFd, out m_State->LocalEndpoint);
                if (res == 0)
                    m_State->Bound = 1;
                return res;
            }
            else
            {
                m_State->Bound = 0;
                m_State->Listening = 0;
                m_State->LocalEndpoint = default;
                if (m_State->ManagedHandle == 0)
                    m_State->ManagedHandle = ManagedUdpSocketFallback.AllocateHandle();
                int res = ManagedUdpSocketFallback.Bind(m_State->ManagedHandle, endpoint, out m_State->LocalEndpoint);
                if (res == 0)
                    m_State->Bound = 1;
                return res;
            }
        }

        public int Listen()
        {
            if (m_State == null || m_State->Bound == 0)
                return (int)StatusCode.NetworkStateMismatch;
            m_State->Listening = 1;
            return (int)StatusCode.Success;
        }

        public JobHandle ScheduleReceive(ref ReceiveJobArguments arguments, JobHandle dep)
        {
            dep.Complete();
            if (m_State == null || m_State->Bound == 0)
                return default;

            int err;
            if (PosixUdpSocket.IsSupported)
                err = PosixUdpSocket.ReceiveIntoQueue(m_State->PosixFd, ref arguments.ReceiveQueue);
            else
                err = ManagedUdpSocketFallback.ReceiveQueue(m_State->ManagedHandle, ref arguments.ReceiveQueue);

            arguments.ReceiveResult.ErrorCode = err;
            return default;
        }

        public JobHandle ScheduleSend(ref SendJobArguments arguments, JobHandle dep)
        {
            dep.Complete();
            if (m_State == null || m_State->Bound == 0 || !arguments.SendQueue.IsCreated)
                return default;

            if (PosixUdpSocket.IsSupported)
            {
                int fd = m_State->PosixFd;
                int count = arguments.SendQueue.Count;
                for (int i = 0; i < count; i++)
                {
                    var proc = arguments.SendQueue[i];
                    if (proc.IsDropped || proc.Length <= 0)
                        continue;
                    PosixUdpSocket.SendTo(fd, proc.GetUnsafePayloadPtr(), proc.Length, ref proc.EndpointRef);
                }
            }
            else
            {
                ManagedUdpSocketFallback.SendQueue(m_State->ManagedHandle, ref arguments.SendQueue);
            }

            return default;
        }

        public void Dispose()
        {
            if (m_State == null)
                return;

            if (PosixUdpSocket.IsSupported)
            {
                PosixUdpSocket.CloseSocket(ref m_State->PosixFd);
            }
            else if (m_State->ManagedHandle != 0)
            {
                ManagedUdpSocketFallback.ReleaseHandle(m_State->ManagedHandle);
                m_State->ManagedHandle = 0;
            }

            UnsafeUtility.Free(m_State, Allocator.Persistent);
            m_State = null;
        }
    }

    [Obsolete("BaselibNetworkInterface has been deprecated. Use UDPNetworkInterface instead (UnityUpgradable) -> UDPNetworkInterface")]
    public struct BaselibNetworkInterface : INetworkInterface
    {
        private UDPNetworkInterface m_Inner;

        public NetworkEndpoint LocalEndpoint => m_Inner.LocalEndpoint;
        public int Initialize(ref NetworkSettings settings, ref int packetPadding) => m_Inner.Initialize(ref settings, ref packetPadding);
        public int Bind(NetworkEndpoint endpoint) => m_Inner.Bind(endpoint);
        public int Listen() => m_Inner.Listen();
        public JobHandle ScheduleReceive(ref ReceiveJobArguments arguments, JobHandle dep) => m_Inner.ScheduleReceive(ref arguments, dep);
        public JobHandle ScheduleSend(ref SendJobArguments arguments, JobHandle dep) => m_Inner.ScheduleSend(ref arguments, dep);
        public void Dispose() => m_Inner.Dispose();
    }
}
