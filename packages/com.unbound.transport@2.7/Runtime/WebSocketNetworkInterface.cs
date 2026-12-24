// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Networking.Transport.Error;
using Unity.Networking.Transport.TLS;

namespace Unity.Networking.Transport
{
    internal static unsafe class WebSocketRuntime
    {
        private const string WsGuid = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";

        private enum PeerState
        {
            ConnectingTcp,
            TlsHandshaking,
            WaitingForServerResponse,
            WaitingForClientRequest,
            Open,
            Closed
        }

        private sealed class PeerConnection
        {
            public Socket Socket;
            public SslStream TlsStream;
            public Task TlsAuthTask;
            public Task<int> TlsReadTask;
            public byte[] TlsReadScratch;
            public NetworkEndpoint RemoteEndpoint;
            public PeerState State;
            public bool IsClient;
            public uint PendingClientNonce;
            public bool AuthFailed;
            public byte[] RecvBuf = new byte[16384];
            public int RecvLen;
            public byte[] SendBuf = new byte[16384];
            public int SendOffset;
            public int SendLen;
            public List<byte[]> PendingPayloads = new List<byte[]>(8);
            public uint MaskRng = 0x5A3C96E1u;

            public void QueueRawBytes(byte[] data, int offset, int len)
            {
                EnsureSendCapacity(len);
                Buffer.BlockCopy(data, offset, SendBuf, SendLen, len);
                SendLen += len;
            }

            public void EnsureSendCapacity(int additional)
            {
                if (SendOffset > 0 && SendLen - SendOffset + additional <= SendBuf.Length)
                {
                    int rem = SendLen - SendOffset;
                    if (rem > 0) Buffer.BlockCopy(SendBuf, SendOffset, SendBuf, 0, rem);
                    SendOffset = 0;
                    SendLen = rem;
                    return;
                }
                int needed = SendLen + additional;
                if (needed > SendBuf.Length)
                {
                    int newCap = SendBuf.Length * 2;
                    while (newCap < needed) newCap *= 2;
                    Array.Resize(ref SendBuf, newCap);
                }
            }

            public void EnsureRecvCapacity(int additional)
            {
                int needed = RecvLen + additional;
                if (needed > RecvBuf.Length)
                {
                    int newCap = RecvBuf.Length * 2;
                    while (newCap < needed) newCap *= 2;
                    Array.Resize(ref RecvBuf, newCap);
                }
            }

            public void ConsumeRecv(int count)
            {
                if (count <= 0) return;
                if (count >= RecvLen)
                {
                    RecvLen = 0;
                    return;
                }
                int rem = RecvLen - count;
                Buffer.BlockCopy(RecvBuf, count, RecvBuf, 0, rem);
                RecvLen = rem;
            }

            public void QueueBinaryFrame(void* payloadPtr, int payloadLen)
            {
                int headerLen = 2 + (payloadLen >= 126 ? (payloadLen <= 65535 ? 2 : 8) : 0) + (IsClient ? 4 : 0);
                EnsureSendCapacity(headerLen + payloadLen);

                int p = SendLen;
                SendBuf[p++] = 0x82; // FIN=1, opcode=2 (binary)
                byte maskBit = IsClient ? (byte)0x80 : (byte)0x00;

                if (payloadLen < 126)
                {
                    SendBuf[p++] = (byte)(maskBit | payloadLen);
                }
                else if (payloadLen <= 65535)
                {
                    SendBuf[p++] = (byte)(maskBit | 126);
                    SendBuf[p++] = (byte)((payloadLen >> 8) & 0xFF);
                    SendBuf[p++] = (byte)(payloadLen & 0xFF);
                }
                else
                {
                    SendBuf[p++] = (byte)(maskBit | 127);
                    ulong ulen = (ulong)payloadLen;
                    for (int shift = 56; shift >= 0; shift -= 8)
                        SendBuf[p++] = (byte)((ulen >> shift) & 0xFF);
                }

                if (IsClient)
                {
                    uint r = MaskRng = MaskRng * 1664525u + 1013904223u;
                    byte m0 = (byte)(r & 0xFF);
                    byte m1 = (byte)((r >> 8) & 0xFF);
                    byte m2 = (byte)((r >> 16) & 0xFF);
                    byte m3 = (byte)((r >> 24) & 0xFF);
                    SendBuf[p++] = m0;
                    SendBuf[p++] = m1;
                    SendBuf[p++] = m2;
                    SendBuf[p++] = m3;

                    byte* src = (byte*)payloadPtr;
                    for (int i = 0; i < payloadLen; i++)
                    {
                        byte m = (i & 3) switch { 0 => m0, 1 => m1, 2 => m2, _ => m3 };
                        SendBuf[p++] = (byte)(src[i] ^ m);
                    }
                }
                else
                {
                    if (payloadLen > 0)
                    {
                        fixed (byte* dst = SendBuf)
                            UnsafeUtility.MemCpy(dst + p, payloadPtr, payloadLen);
                        p += payloadLen;
                    }
                }

                SendLen = p;
            }

            public void QueueControlFrame(byte opcode, byte[] payload, int offset, int len)
            {
                if (len > 125) len = 125;
                int headerLen = 2 + (IsClient ? 4 : 0);
                EnsureSendCapacity(headerLen + len);
                int p = SendLen;
                SendBuf[p++] = (byte)(0x80 | (opcode & 0x0F));
                SendBuf[p++] = (byte)((IsClient ? 0x80 : 0x00) | len);
                if (IsClient)
                {
                    SendBuf[p++] = 0; SendBuf[p++] = 0; SendBuf[p++] = 0; SendBuf[p++] = 0;
                }
                if (len > 0 && payload != null)
                {
                    Buffer.BlockCopy(payload, offset, SendBuf, p, len);
                    p += len;
                }
                SendLen = p;
            }

            public void FlushSend()
            {
                if (Socket == null || State == PeerState.Closed || SendOffset >= SendLen)
                    return;
                if (TlsStream != null)
                {
                    if (State == PeerState.TlsHandshaking) return;
                    try
                    {
                        TlsStream.Write(SendBuf, SendOffset, SendLen - SendOffset);
                        SendOffset = 0;
                        SendLen = 0;
                    }
                    catch
                    {
                        Close();
                    }
                    return;
                }
                try
                {
                    while (SendOffset < SendLen)
                    {
                        int sent = Socket.Send(SendBuf, SendOffset, SendLen - SendOffset, SocketFlags.None);
                        if (sent <= 0) break;
                        SendOffset += sent;
                    }
                    if (SendOffset >= SendLen)
                    {
                        SendOffset = 0;
                        SendLen = 0;
                    }
                }
                catch (SocketException se)
                {
                    if (se.SocketErrorCode != SocketError.WouldBlock)
                        Close();
                }
                catch
                {
                    Close();
                }
            }

            public void Close()
            {
                State = PeerState.Closed;
                if (TlsStream != null)
                {
                    try { TlsStream.Dispose(); } catch { }
                    TlsStream = null;
                }
                if (Socket != null)
                {
                    try { Socket.Close(); } catch { }
                    Socket = null;
                }
            }
        }

        private sealed class Session
        {
            public Socket Listener;
            public NetworkEndpoint LocalEndpoint;
            public string Path = "/";
            public bool Bound;
            public bool Listening;
            public bool UseTls;
            public SecureSessionContext TlsContext;
            public readonly List<PeerConnection> Peers = new List<PeerConnection>(8);

            public PeerConnection FindPeer(NetworkEndpoint ep)
            {
                for (int i = 0; i < Peers.Count; i++)
                {
                    if (Peers[i].State != PeerState.Closed && Peers[i].RemoteEndpoint.Equals(ep))
                        return Peers[i];
                }
                return null;
            }

            public void Dispose()
            {
                for (int i = 0; i < Peers.Count; i++)
                    Peers[i].Close();
                Peers.Clear();
                if (Listener != null)
                {
                    try { Listener.Close(); } catch { }
                    Listener = null;
                }
                TlsContext?.Dispose();
                TlsContext = null;
                Bound = false;
                Listening = false;
            }
        }

        private static readonly object s_Lock = new object();
        private static Session[] s_Sessions = new Session[32];

        public static int AllocateSession(string path, bool useTls, SecureNetworkProtocolParameter tlsParam)
        {
            lock (s_Lock)
            {
                var s = new Session
                {
                    Path = string.IsNullOrEmpty(path) ? "/" : path,
                    UseTls = useTls,
                    TlsContext = useTls ? SecureSessionContext.Create(tlsParam) : null
                };
                for (int i = 1; i < s_Sessions.Length; i++)
                {
                    if (s_Sessions[i] == null)
                    {
                        s_Sessions[i] = s;
                        return i;
                    }
                }
                int idx = s_Sessions.Length;
                Array.Resize(ref s_Sessions, idx * 2);
                s_Sessions[idx] = s;
                return idx;
            }
        }

        public static void ReleaseSession(int handle)
        {
            if (handle <= 0) return;
            Session s;
            lock (s_Lock)
            {
                if (handle >= s_Sessions.Length) return;
                s = s_Sessions[handle];
                s_Sessions[handle] = null;
            }
            s?.Dispose();
        }

        private static Session GetSession(int handle)
        {
            lock (s_Lock)
            {
                return (handle > 0 && handle < s_Sessions.Length) ? s_Sessions[handle] : null;
            }
        }

        public static NetworkEndpoint GetLocalEndpoint(int handle)
        {
            var s = GetSession(handle);
            return s != null ? s.LocalEndpoint : default;
        }

        public static int Bind(int handle, NetworkEndpoint endpoint)
        {
            var s = GetSession(handle);
            if (s == null || !endpoint.IsValid)
                return (int)StatusCode.NetworkArgumentMismatch;

            try
            {
                s.Bound = false;
                s.Listening = false;
                s.LocalEndpoint = default;
                if (s.Listener != null)
                {
                    try { s.Listener.Close(); } catch { }
                    s.Listener = null;
                }

                bool ipv6 = endpoint.Family == NetworkFamily.Ipv6;
                var sock = new Socket(ipv6 ? AddressFamily.InterNetworkV6 : AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                sock.Blocking = false;
                sock.NoDelay = true;
                sock.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);

                IPAddress ip = ToIPAddress(endpoint);
                sock.Bind(new IPEndPoint(ip, endpoint.Port));
                s.Listener = sock;
                s.Bound = true;
                if (sock.LocalEndPoint is IPEndPoint lep)
                    s.LocalEndpoint = FromIPEndPoint(lep);
                else
                    s.LocalEndpoint = endpoint;
                return (int)StatusCode.Success;
            }
            catch
            {
                return (int)StatusCode.NetworkSocketError;
            }
        }

        public static int Listen(int handle)
        {
            var s = GetSession(handle);
            if (s == null || !s.Bound || s.Listener == null)
                return (int)StatusCode.NetworkStateMismatch;
            try
            {
                s.Listener.Listen(64);
                s.Listening = true;
                return (int)StatusCode.Success;
            }
            catch
            {
                return (int)StatusCode.NetworkSocketError;
            }
        }

        public static void Receive(int handle, ref PacketsQueue queue)
        {
            var s = GetSession(handle);
            if (s == null || !queue.IsCreated)
                return;

            // Accept incoming TCP connections if listening
            if (s.Listening && s.Listener != null)
            {
                while (true)
                {
                    try
                    {
                        if (!s.Listener.Poll(0, SelectMode.SelectRead))
                            break;
                        Socket clientSock = s.Listener.Accept();
                        clientSock.NoDelay = true;
                        var remoteEp = clientSock.RemoteEndPoint is IPEndPoint rep ? FromIPEndPoint(rep) : default;
                        var acceptedPeer = new PeerConnection
                        {
                            Socket = clientSock,
                            RemoteEndpoint = remoteEp,
                            State = s.UseTls ? PeerState.TlsHandshaking : PeerState.WaitingForClientRequest,
                            IsClient = false
                        };
                        if (s.UseTls)
                        {
                            StartServerTls(acceptedPeer, s.TlsContext);
                        }
                        else
                        {
                            clientSock.Blocking = false;
                        }
                        s.Peers.Add(acceptedPeer);
                    }
                    catch
                    {
                        break;
                    }
                }
            }

            // Pump all peers
            for (int i = s.Peers.Count - 1; i >= 0; i--)
            {
                var peer = s.Peers[i];
                if (peer.AuthFailed)
                {
                    EnqueueAuthFailureReject(peer, ref queue);
                    peer.Close();
                    s.Peers.RemoveAt(i);
                    continue;
                }
                if (peer.State == PeerState.Closed)
                {
                    s.Peers.RemoveAt(i);
                    continue;
                }

                if (peer.State == PeerState.ConnectingTcp)
                {
                    if (peer.Socket.Poll(0, SelectMode.SelectError))
                    {
                        peer.Close();
                        s.Peers.RemoveAt(i);
                        continue;
                    }
                    if (peer.Socket.Poll(0, SelectMode.SelectWrite))
                    {
                        int sockErr = 0;
                        try
                        {
                            sockErr = (int)peer.Socket.GetSocketOption(SocketOptionLevel.Socket, SocketOptionName.Error);
                        }
                        catch
                        {
                            sockErr = -1;
                        }
                        if (sockErr != 0)
                        {
                            // TCP connect failed (e.g. ECONNREFUSED); close without AuthFailed so driver retries normally
                            peer.Close();
                            s.Peers.RemoveAt(i);
                            continue;
                        }

                        if (s.UseTls)
                        {
                            peer.State = PeerState.TlsHandshaking;
                            StartClientTls(peer, s.TlsContext);
                            if (peer.AuthFailed)
                            {
                                EnqueueAuthFailureReject(peer, ref queue);
                                peer.Close();
                                s.Peers.RemoveAt(i);
                            }
                        }
                        else
                        {
                            SendClientUpgradeRequest(peer, s.Path);
                            peer.State = PeerState.WaitingForServerResponse;
                        }
                    }
                    continue;
                }

                if (peer.State == PeerState.TlsHandshaking)
                {
                    if (peer.TlsAuthTask == null)
                    {
                        peer.AuthFailed = true;
                        EnqueueAuthFailureReject(peer, ref queue);
                        peer.Close();
                        s.Peers.RemoveAt(i);
                        continue;
                    }
                    if (!peer.TlsAuthTask.IsCompleted)
                        continue;
                    if (peer.TlsAuthTask.IsFaulted || peer.TlsAuthTask.IsCanceled)
                    {
                        peer.AuthFailed = true;
                        EnqueueAuthFailureReject(peer, ref queue);
                        peer.Close();
                        s.Peers.RemoveAt(i);
                        continue;
                    }
                    peer.TlsAuthTask = null;
                    if (peer.IsClient)
                    {
                        SendClientUpgradeRequest(peer, s.Path);
                        peer.State = PeerState.WaitingForServerResponse;
                    }
                    else
                    {
                        peer.State = PeerState.WaitingForClientRequest;
                    }
                }

                peer.FlushSend();

                // Read available bytes
                if (peer.TlsStream != null)
                {
                    PumpTlsRead(peer);
                }
                else
                {
                    while (peer.State != PeerState.Closed)
                    {
                        try
                        {
                            peer.EnsureRecvCapacity(4096);
                            int avail = peer.RecvBuf.Length - peer.RecvLen;
                            int n = peer.Socket.Receive(peer.RecvBuf, peer.RecvLen, avail, SocketFlags.None);
                            if (n == 0)
                            {
                                peer.Close();
                                break;
                            }
                            peer.RecvLen += n;
                        }
                        catch (SocketException se)
                        {
                            if (se.SocketErrorCode == SocketError.WouldBlock) break;
                            peer.Close();
                            break;
                        }
                        catch
                        {
                            peer.Close();
                            break;
                        }
                    }
                }

                if (peer.State == PeerState.WaitingForClientRequest)
                    ProcessServerHandshake(peer, s.Path);
                else if (peer.State == PeerState.WaitingForServerResponse)
                    ProcessClientHandshake(peer);

                if (peer.State == PeerState.Open)
                {
                    ProcessFrames(peer, ref queue);
                    peer.FlushSend();
                }

                if (peer.State == PeerState.Closed)
                    s.Peers.RemoveAt(i);
            }
        }

        public static void Send(int handle, ref PacketsQueue queue)
        {
            var s = GetSession(handle);
            if (s == null || !queue.IsCreated)
                return;

            int count = queue.Count;
            for (int i = 0; i < count; i++)
            {
                var proc = queue[i];
                if (proc.IsDropped || proc.Length <= 0)
                    continue;

                NetworkEndpoint dest = proc.EndpointRef;
                PeerConnection peer = s.FindPeer(dest);
                if (peer == null)
                {
                    // Initiate outbound client WebSocket TCP connection
                    peer = ConnectClientPeer(s, dest);
                    if (peer == null) continue;
                }

                if (peer.State == PeerState.Open)
                {
                    peer.QueueBinaryFrame(proc.GetUnsafePayloadPtr(), proc.Length);
                    peer.FlushSend();
                }
                else
                {
                    // Capture clientNonce from PktConnectionRequest (0xA1) so TLS handshake failure can synthesize AuthenticationFailure
                    byte* pPtr = (byte*)proc.GetUnsafePayloadPtr();
                    if (proc.Length >= 5 && pPtr[0] == 0xA1)
                        peer.PendingClientNonce = *(uint*)(pPtr + 1);

                    byte[] copy = new byte[proc.Length];
                    fixed (byte* dstPtr = copy)
                        UnsafeUtility.MemCpy(dstPtr, pPtr, proc.Length);
                    peer.PendingPayloads.Add(copy);
                }
            }
        }

        private static PeerConnection ConnectClientPeer(Session s, NetworkEndpoint dest)
        {
            try
            {
                bool ipv6 = dest.Family == NetworkFamily.Ipv6;
                var sock = new Socket(ipv6 ? AddressFamily.InterNetworkV6 : AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                sock.Blocking = false;
                sock.NoDelay = true;
                var peer = new PeerConnection
                {
                    Socket = sock,
                    RemoteEndpoint = dest,
                    State = PeerState.ConnectingTcp,
                    IsClient = true
                };
                try
                {
                    sock.Connect(new IPEndPoint(ToIPAddress(dest), dest.Port));
                    if (s.UseTls)
                    {
                        peer.State = PeerState.TlsHandshaking;
                        StartClientTls(peer, s.TlsContext);
                    }
                    else
                    {
                        SendClientUpgradeRequest(peer, s.Path);
                        peer.State = PeerState.WaitingForServerResponse;
                        peer.FlushSend();
                    }
                }
                catch (SocketException se)
                {
                    if (se.SocketErrorCode != SocketError.WouldBlock && se.SocketErrorCode != SocketError.InProgress)
                    {
                        peer.Close();
                        return null;
                    }
                }
                s.Peers.Add(peer);
                return peer;
            }
            catch
            {
                return null;
            }
        }

        private static void EnqueueAuthFailureReject(PeerConnection peer, ref PacketsQueue queue)
        {
            if (!peer.IsClient || peer.PendingClientNonce == 0 || !queue.IsCreated)
                return;
            if (queue.EnqueuePacket(out PacketProcessor proc))
            {
                proc.EndpointRef = peer.RemoteEndpoint;
                byte* dst = (byte*)proc.GetUnsafePayloadPtr();
                dst[0] = 0xA9; // ProtocolMagic (0xA0) | PktSecureConnectReject (9)
                *(uint*)(dst + 1) = peer.PendingClientNonce;
                dst[5] = (byte)DisconnectReason.AuthenticationFailure;
                proc.SetLengthDirect(6);
            }
        }

        private static void StartServerTls(PeerConnection peer, SecureSessionContext ctx)
        {
            if (ctx == null || !ctx.IsValidForServerHandshake)
            {
                peer.Close();
                return;
            }
            try
            {
                peer.Socket.Blocking = true;
                var netStream = new NetworkStream(peer.Socket, ownsSocket: false);
                bool requestClientCert = ctx.ClientAuthPolicy != SecureClientAuthPolicy.None;
                RemoteCertificateValidationCallback cb = requestClientCert
                    ? SecureSessionContext.CreateSslValidationCallback(
                        ctx.CaCertificate,
                        ctx.ExpectedHostname,
                        allowNullCertificate: ctx.ClientAuthPolicy == SecureClientAuthPolicy.Optional)
                    : null;
                peer.TlsStream = new SslStream(netStream, leaveInnerStreamOpen: false, userCertificateValidationCallback: cb);
                peer.TlsReadScratch = new byte[4096];
                peer.TlsAuthTask = peer.TlsStream.AuthenticateAsServerAsync(
                    ctx.LocalCertificate,
                    clientCertificateRequired: requestClientCert,
                    enabledSslProtocols: SslProtocols.Tls12,
                    checkCertificateRevocation: false);
            }
            catch
            {
                peer.Close();
            }
        }

        private static void StartClientTls(PeerConnection peer, SecureSessionContext ctx)
        {
            if (ctx == null || !ctx.IsValidForClientHandshake)
            {
                peer.AuthFailed = true;
                return;
            }
            try
            {
                peer.Socket.Blocking = true;
                var netStream = new NetworkStream(peer.Socket, ownsSocket: false);
                var cb = SecureSessionContext.CreateSslValidationCallback(ctx.CaCertificate, ctx.ExpectedHostname);
                peer.TlsStream = new SslStream(netStream, leaveInnerStreamOpen: false, userCertificateValidationCallback: cb);
                peer.TlsReadScratch = new byte[4096];
                var clientCerts = new X509CertificateCollection();
                if (ctx.LocalCertificate != null)
                    clientCerts.Add(ctx.LocalCertificate);
                peer.TlsAuthTask = peer.TlsStream.AuthenticateAsClientAsync(
                    ctx.ExpectedHostname,
                    clientCerts,
                    SslProtocols.Tls12,
                    checkCertificateRevocation: false);
            }
            catch
            {
                peer.AuthFailed = true;
            }
        }

        private static void PumpTlsRead(PeerConnection peer)
        {
            if (peer.TlsStream == null || peer.State == PeerState.Closed) return;
            for (int iter = 0; iter < 16; iter++)
            {
                if (peer.TlsReadTask == null)
                {
                    try
                    {
                        peer.TlsReadTask = peer.TlsStream.ReadAsync(peer.TlsReadScratch, 0, peer.TlsReadScratch.Length);
                    }
                    catch
                    {
                        peer.Close();
                        return;
                    }
                }
                if (!peer.TlsReadTask.IsCompleted)
                    return;
                if (peer.TlsReadTask.IsFaulted || peer.TlsReadTask.IsCanceled)
                {
                    peer.TlsReadTask = null;
                    peer.Close();
                    return;
                }
                int n = peer.TlsReadTask.Result;
                peer.TlsReadTask = null;
                if (n <= 0)
                {
                    peer.Close();
                    return;
                }
                peer.EnsureRecvCapacity(n);
                Buffer.BlockCopy(peer.TlsReadScratch, 0, peer.RecvBuf, peer.RecvLen, n);
                peer.RecvLen += n;
            }
        }

        private static void SendClientUpgradeRequest(PeerConnection peer, string path)
        {
            string reqPath = string.IsNullOrEmpty(path) ? "/" : (path[0] == '/' ? path : "/" + path);
            string key = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
            string req =
                $"GET {reqPath} HTTP/1.1\r\n" +
                $"Host: {peer.RemoteEndpoint.Address}\r\n" +
                "Upgrade: websocket\r\n" +
                "Connection: Upgrade\r\n" +
                $"Sec-WebSocket-Key: {key}\r\n" +
                "Sec-WebSocket-Version: 13\r\n\r\n";
            byte[] bytes = Encoding.ASCII.GetBytes(req);
            peer.QueueRawBytes(bytes, 0, bytes.Length);
            peer.FlushSend();
        }

        private static int FindHeaderEnd(byte[] buf, int len)
        {
            for (int i = 0; i <= len - 4; i++)
            {
                if (buf[i] == '\r' && buf[i + 1] == '\n' && buf[i + 2] == '\r' && buf[i + 3] == '\n')
                    return i + 4;
            }
            return -1;
        }

        private static void ProcessServerHandshake(PeerConnection peer, string expectedPath)
        {
            int hdrEnd = FindHeaderEnd(peer.RecvBuf, peer.RecvLen);
            if (hdrEnd < 0) return;

            string text = Encoding.ASCII.GetString(peer.RecvBuf, 0, hdrEnd);
            peer.ConsumeRecv(hdrEnd);

            string[] lines = text.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length == 0)
            {
                peer.Close();
                return;
            }

            string[] reqParts = lines[0].Split(' ');
            if (reqParts.Length < 2 || !string.Equals(reqParts[0], "GET", StringComparison.OrdinalIgnoreCase))
            {
                peer.Close();
                return;
            }

            string reqPath = reqParts[1];
            string normExpected = string.IsNullOrEmpty(expectedPath) ? "/" : (expectedPath[0] == '/' ? expectedPath : "/" + expectedPath);
            if (!string.Equals(reqPath, normExpected, StringComparison.Ordinal))
            {
                byte[] bad = Encoding.ASCII.GetBytes("HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\n\r\n");
                peer.QueueRawBytes(bad, 0, bad.Length);
                peer.FlushSend();
                peer.Close();
                return;
            }

            string wsKey = null;
            for (int i = 1; i < lines.Length; i++)
            {
                int colon = lines[i].IndexOf(':');
                if (colon > 0)
                {
                    string hname = lines[i].Substring(0, colon).Trim();
                    if (string.Equals(hname, "Sec-WebSocket-Key", StringComparison.OrdinalIgnoreCase))
                    {
                        wsKey = lines[i].Substring(colon + 1).Trim();
                        break;
                    }
                }
            }

            if (string.IsNullOrEmpty(wsKey))
            {
                peer.Close();
                return;
            }

            string acceptKey;
            using (var sha1 = SHA1.Create())
            {
                byte[] hash = sha1.ComputeHash(Encoding.ASCII.GetBytes(wsKey + WsGuid));
                acceptKey = Convert.ToBase64String(hash);
            }

            string resp =
                "HTTP/1.1 101 Switching Protocols\r\n" +
                "Upgrade: websocket\r\n" +
                "Connection: Upgrade\r\n" +
                $"Sec-WebSocket-Accept: {acceptKey}\r\n\r\n";
            byte[] respBytes = Encoding.ASCII.GetBytes(resp);
            peer.QueueRawBytes(respBytes, 0, respBytes.Length);
            peer.State = PeerState.Open;
            peer.FlushSend();
        }

        private static void ProcessClientHandshake(PeerConnection peer)
        {
            int hdrEnd = FindHeaderEnd(peer.RecvBuf, peer.RecvLen);
            if (hdrEnd < 0) return;

            string text = Encoding.ASCII.GetString(peer.RecvBuf, 0, hdrEnd);
            peer.ConsumeRecv(hdrEnd);

            if (!text.StartsWith("HTTP/1.1 101", StringComparison.OrdinalIgnoreCase))
            {
                peer.Close();
                return;
            }

            peer.State = PeerState.Open;
            for (int i = 0; i < peer.PendingPayloads.Count; i++)
            {
                byte[] payload = peer.PendingPayloads[i];
                fixed (byte* p = payload)
                    peer.QueueBinaryFrame(p, payload.Length);
            }
            peer.PendingPayloads.Clear();
            peer.FlushSend();
        }

        private static void ProcessFrames(PeerConnection peer, ref PacketsQueue queue)
        {
            while (peer.RecvLen >= 2)
            {
                byte b0 = peer.RecvBuf[0];
                byte b1 = peer.RecvBuf[1];
                byte opcode = (byte)(b0 & 0x0F);
                bool masked = (b1 & 0x80) != 0;
                long payloadLen = b1 & 0x7F;
                int offset = 2;

                if (payloadLen == 126)
                {
                    if (peer.RecvLen < 4) return;
                    payloadLen = (peer.RecvBuf[2] << 8) | peer.RecvBuf[3];
                    offset = 4;
                }
                else if (payloadLen == 127)
                {
                    if (peer.RecvLen < 10) return;
                    ulong u = 0;
                    for (int k = 0; k < 8; k++)
                        u = (u << 8) | peer.RecvBuf[2 + k];
                    if (u > int.MaxValue)
                    {
                        peer.Close();
                        return;
                    }
                    payloadLen = (long)u;
                    offset = 10;
                }

                int maskOffset = offset;
                if (masked)
                    offset += 4;

                long totalFrameLen = offset + payloadLen;
                if (peer.RecvLen < totalFrameLen)
                    return;

                // Backpressure: do not unmask or consume binary/text frames if receive queue is full!
                if ((opcode == 0x02 || opcode == 0x01) && queue.Count >= queue.Capacity)
                    return;

                int pLen = (int)payloadLen;
                if (masked && pLen > 0)
                {
                    byte m0 = peer.RecvBuf[maskOffset];
                    byte m1 = peer.RecvBuf[maskOffset + 1];
                    byte m2 = peer.RecvBuf[maskOffset + 2];
                    byte m3 = peer.RecvBuf[maskOffset + 3];
                    for (int i = 0; i < pLen; i++)
                    {
                        byte m = (i & 3) switch { 0 => m0, 1 => m1, 2 => m2, _ => m3 };
                        peer.RecvBuf[offset + i] ^= m;
                    }
                }

                if (opcode == 0x02 || opcode == 0x01) // Binary or Text
                {
                    if (queue.EnqueuePacket(out PacketProcessor proc))
                    {
                        proc.EndpointRef = peer.RemoteEndpoint;
                        if (pLen > 0 && pLen <= proc.BytesAvailableAtEnd)
                        {
                            fixed (byte* src = peer.RecvBuf)
                                proc.AppendToPayload(src + offset, pLen);
                        }
                    }
                }
                else if (opcode == 0x09) // Ping -> Pong
                {
                    peer.QueueControlFrame(0x0A, peer.RecvBuf, offset, pLen);
                }
                else if (opcode == 0x08) // Close
                {
                    peer.QueueControlFrame(0x08, null, 0, 0);
                    peer.FlushSend();
                    peer.Close();
                    return;
                }

                peer.ConsumeRecv((int)totalFrameLen);
            }
        }

        private static IPAddress ToIPAddress(NetworkEndpoint ep)
        {
            int len = ep.Family == NetworkFamily.Ipv6 ? 16 : 4;
            byte[] bytes = new byte[len];
            for (int i = 0; i < len; i++) bytes[i] = ep.Transferrable.addressBytes[i];
            return new IPAddress(bytes);
        }

        private static NetworkEndpoint FromIPEndPoint(IPEndPoint ep)
        {
            NetworkEndpoint result = default;
            byte[] bytes = ep.Address.GetAddressBytes();
            if (bytes.Length == 4)
            {
                result.Family = NetworkFamily.Ipv4;
                for (int i = 0; i < 4; i++) result.Transferrable.addressBytes[i] = bytes[i];
            }
            else if (bytes.Length == 16)
            {
                result.Family = NetworkFamily.Ipv6;
                for (int i = 0; i < 16; i++) result.Transferrable.addressBytes[i] = bytes[i];
            }
            result.Port = (ushort)ep.Port;
            return result;
        }
    }

    [BurstCompile]
    public struct WebSocketNetworkInterface : INetworkInterface
    {
        internal int m_Handle;

        public NetworkEndpoint LocalEndpoint => WebSocketRuntime.GetLocalEndpoint(m_Handle);

        public int Initialize(ref NetworkSettings settings, ref int packetPadding)
        {
            string path = "/";
            bool useTls = false;
            SecureNetworkProtocolParameter tlsParam = default;
            if (settings.IsCreated)
            {
                if (settings.TryGet(out WebSocketParameter wsParam) && wsParam.Path.Length > 0)
                    path = wsParam.Path.ToString();
                useTls = settings.TryGet(out tlsParam);
            }
            if (m_Handle == 0)
                m_Handle = WebSocketRuntime.AllocateSession(path, useTls, tlsParam);
            return (int)StatusCode.Success;
        }

        public int Bind(NetworkEndpoint endpoint)
        {
            if (m_Handle == 0)
                m_Handle = WebSocketRuntime.AllocateSession("/", false, default);
            return WebSocketRuntime.Bind(m_Handle, endpoint);
        }

        public int Listen()
        {
            return WebSocketRuntime.Listen(m_Handle);
        }

        public JobHandle ScheduleReceive(ref ReceiveJobArguments arguments, JobHandle dep)
        {
            dep.Complete();
            WebSocketRuntime.Receive(m_Handle, ref arguments.ReceiveQueue);
            arguments.ReceiveResult.ErrorCode = 0;
            return default;
        }

        public JobHandle ScheduleSend(ref SendJobArguments arguments, JobHandle dep)
        {
            dep.Complete();
            WebSocketRuntime.Send(m_Handle, ref arguments.SendQueue);
            return default;
        }

        public void Dispose()
        {
            if (m_Handle != 0)
            {
                WebSocketRuntime.ReleaseSession(m_Handle);
                m_Handle = 0;
            }
        }
    }
}
