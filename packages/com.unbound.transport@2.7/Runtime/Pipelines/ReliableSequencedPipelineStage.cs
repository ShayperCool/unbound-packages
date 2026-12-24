// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.CompilerServices;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Networking.Transport.Error;
using Unity.Networking.Transport.Utilities;

namespace Unity.Networking.Transport.Utilities
{
    public unsafe struct ReliableUtility
    {
        public const int DefaultMinimumResendTime = 64;
        public const int DefaultMaximumResendTime = 200;

        [Obsolete("Renamed to DefaultMaximumResendTime. (UnityUpgradable) -> DefaultMaximumResendTime")]
        public const int MaximumResendTime = 200;

        [Serializable]
        public struct Parameters : INetworkParameter
        {
            public int WindowSize;
            public int MinimumResendTime;
            public int MaximumResendTime;

            public bool Validate()
            {
                return WindowSize > 0
                    && WindowSize <= 2040
                    && MinimumResendTime > 0
                    && MaximumResendTime >= MinimumResendTime;
            }
        }

        public struct RTTInfo
        {
            public int LastRtt;
            public float SmoothedRtt;
            public float SmoothedVariance;
            public int ResendTimeout;
        }

        public struct Statistics
        {
            public int PacketsSent;
            public int PacketsReceived;
            public int PacketsResent;
            public int PacketsDropped;
            public int PacketsDuplicated;
            public int PacketsOutOfOrder;
            public int PacketsStale;
            public int AcksSent;
            public int AcksReceived;

            public static Statistics operator +(Statistics left, Statistics right)
            {
                return new Statistics
                {
                    PacketsSent = left.PacketsSent + right.PacketsSent,
                    PacketsReceived = left.PacketsReceived + right.PacketsReceived,
                    PacketsResent = left.PacketsResent + right.PacketsResent,
                    PacketsDropped = left.PacketsDropped + right.PacketsDropped,
                    PacketsDuplicated = left.PacketsDuplicated + right.PacketsDuplicated,
                    PacketsOutOfOrder = left.PacketsOutOfOrder + right.PacketsOutOfOrder,
                    PacketsStale = left.PacketsStale + right.PacketsStale,
                    AcksSent = left.AcksSent + right.AcksSent,
                    AcksReceived = left.AcksReceived + right.AcksReceived
                };
            }
        }

        public struct SharedContext
        {
            public int WindowSize;
            public int MinimumResendTime;
            public int MaximumResendTime;
            public RTTInfo RttInfo;
            public Statistics stats;
        }

        public static void SetMinimumResendTime(int value, NetworkDriver driver, NetworkPipeline pipeline, NetworkConnection connection)
        {
            if (value <= 0 || !driver.IsCreated) return;
            driver.GetPipelineBuffers(
                pipeline,
                NetworkPipelineStageId.Get<ReliableSequencedPipelineStage>(),
                connection,
                out _,
                out _,
                out NativeArray<byte> sharedBuf);
            if (sharedBuf.IsCreated && sharedBuf.Length >= sizeof(SharedContext))
            {
                SharedContext* ctx = (SharedContext*)sharedBuf.GetUnsafePtr();
                ctx->MinimumResendTime = value;
                if (ctx->MaximumResendTime < value)
                    ctx->MaximumResendTime = value;
                if (ctx->RttInfo.ResendTimeout < value)
                    ctx->RttInfo.ResendTimeout = value;
            }
        }

        public static void SetMaximumResendTime(int value, NetworkDriver driver, NetworkPipeline pipeline, NetworkConnection connection)
        {
            if (value <= 0 || !driver.IsCreated) return;
            driver.GetPipelineBuffers(
                pipeline,
                NetworkPipelineStageId.Get<ReliableSequencedPipelineStage>(),
                connection,
                out _,
                out _,
                out NativeArray<byte> sharedBuf);
            if (sharedBuf.IsCreated && sharedBuf.Length >= sizeof(SharedContext))
            {
                SharedContext* ctx = (SharedContext*)sharedBuf.GetUnsafePtr();
                ctx->MaximumResendTime = value;
                if (ctx->MinimumResendTime > value)
                    ctx->MinimumResendTime = value;
                if (ctx->RttInfo.ResendTimeout > value)
                    ctx->RttInfo.ResendTimeout = value;
            }
        }
    }

    public static class ReliableStageParameterExtensions
    {
        public static ref NetworkSettings WithReliableStageParameters(
            this ref NetworkSettings settings,
            int windowSize = 32,
            int minimumResendTime = ReliableUtility.DefaultMinimumResendTime,
            int maximumResendTime = ReliableUtility.DefaultMaximumResendTime)
        {
            var param = new ReliableUtility.Parameters
            {
                WindowSize = windowSize,
                MinimumResendTime = minimumResendTime,
                MaximumResendTime = maximumResendTime
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static ReliableUtility.Parameters GetReliableStageParameters(this ref NetworkSettings settings)
        {
            if (settings.TryGet(out ReliableUtility.Parameters param))
                return param;
            return new ReliableUtility.Parameters
            {
                WindowSize = 32,
                MinimumResendTime = ReliableUtility.DefaultMinimumResendTime,
                MaximumResendTime = ReliableUtility.DefaultMaximumResendTime
            };
        }
    }
}

namespace Unity.Networking.Transport
{
    [BurstCompile]
    public unsafe struct ReliableSequencedPipelineStage : INetworkPipelineStage
    {
        internal const int HeaderSize = 16;
        private const byte FlagHasData = 1;
        private const byte FlagHasAck = 2;

        internal struct StaticConfig
        {
            public int WindowSize;
            public int SlotCapacity;
            public int MinimumResendTime;
            public int MaximumResendTime;
            public int MaxSlotPayload;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int NextPowerOfTwo(int v)
        {
            if (v <= 1) return 1;
            int p = 1;
            while (p < v && p < 2048) p <<= 1;
            return p;
        }

        internal struct SendSlotHeader
        {
            public ushort Seq;
            public byte Occupied;
            public byte ResendCount;
            public int PayloadLength;
            public long FirstSentMs;
            public long LastSentMs;
        }

        internal struct RecvSlotHeader
        {
            public ushort Seq;
            public byte Occupied;
            public byte Reserved;
            public int PayloadLength;
        }

        internal struct SharedInternal
        {
            // Public SharedContext MUST be at offset 0 for GetPipelineBuffers compatibility!
            public ReliableUtility.SharedContext PublicContext;

            // Send state (shared so Receive can process ACKs and free send slots!)
            public ushort NextSendSeq;
            public ushort OldestUnackedSeq;
            public int UnackedCount;
            public int WindowSize;
            public int SlotCapacity;
            public int SlotMask;
            public int MaxSlotPayload;
            public int SendSlotStride;
            public int RecvSlotStride;
            public byte* SendSlotsBase;
            public byte* RecvSlotsBase;

            // Receive / ACK state
            public ushort NextExpectedSeq;
            public byte HasReceivedAny;
            public byte AckDirty;
            public int ResendScanCursor;
            public int UpdateEmittedCount;
            public byte* ResendScratch;
        }

        private static readonly TransportFunctionPointer<NetworkPipelineStage.SendDelegate> s_Send =
            new TransportFunctionPointer<NetworkPipelineStage.SendDelegate>(Send);
        private static readonly TransportFunctionPointer<NetworkPipelineStage.ReceiveDelegate> s_Receive =
            new TransportFunctionPointer<NetworkPipelineStage.ReceiveDelegate>(Receive);
        private static readonly TransportFunctionPointer<NetworkPipelineStage.InitializeConnectionDelegate> s_Init =
            new TransportFunctionPointer<NetworkPipelineStage.InitializeConnectionDelegate>(InitializeConnection);

        public int StaticSize => sizeof(StaticConfig);

        public NetworkPipelineStage StaticInitialize(byte* staticInstanceBuffer, int staticInstanceBufferLength, NetworkSettings settings)
        {
            var rel = settings.IsCreated ? settings.GetReliableStageParameters() : new ReliableUtility.Parameters
            {
                WindowSize = 32,
                MinimumResendTime = ReliableUtility.DefaultMinimumResendTime,
                MaximumResendTime = ReliableUtility.DefaultMaximumResendTime
            };
            var cfg = settings.IsCreated ? settings.GetNetworkConfigParameters() : NetworkConfigParameter.Default;

            int windowSize = rel.WindowSize > 0 ? rel.WindowSize : 32;
            int slotCap = NextPowerOfTwo(windowSize);
            int minResend = rel.MinimumResendTime > 0 ? rel.MinimumResendTime : ReliableUtility.DefaultMinimumResendTime;
            int maxResend = rel.MaximumResendTime >= minResend ? rel.MaximumResendTime : minResend;
            int maxSlotPayload = (cfg.maxMessageSize > 0 ? cfg.maxMessageSize : NetworkParameterConstants.MaxMessageSize) + 64;

            if (staticInstanceBuffer != null && staticInstanceBufferLength >= sizeof(StaticConfig))
            {
                StaticConfig* sc = (StaticConfig*)staticInstanceBuffer;
                sc->WindowSize = windowSize;
                sc->SlotCapacity = slotCap;
                sc->MinimumResendTime = minResend;
                sc->MaximumResendTime = maxResend;
                sc->MaxSlotPayload = maxSlotPayload;
            }

            int sendSlotStride = (sizeof(SendSlotHeader) + maxSlotPayload + 7) & ~7;
            int recvSlotStride = (sizeof(RecvSlotHeader) + maxSlotPayload + 7) & ~7;
            // Extra scratch at end of send buffer for retransmitted packets + headroom
            int sendCap = slotCap * sendSlotStride + maxSlotPayload + 128;
            int recvCap = slotCap * recvSlotStride + maxSlotPayload + 128;

            return new NetworkPipelineStage(
                s_Receive,
                s_Send,
                s_Init,
                ReceiveCapacity: recvCap,
                SendCapacity: sendCap,
                HeaderCapacity: HeaderSize,
                SharedStateCapacity: sizeof(SharedInternal),
                PayloadCapacity: 0);
        }

        private static void InitializeConnection(
            byte* staticInstanceBuffer, int staticInstanceBufferLength,
            byte* sendProcessBuffer, int sendProcessBufferLength,
            byte* recvProcessBuffer, int recvProcessBufferLength,
            byte* sharedProcessBuffer, int sharedProcessBufferLength)
        {
            if (sharedProcessBuffer == null || sharedProcessBufferLength < sizeof(SharedInternal))
                return;

            UnsafeUtility.MemClear(sharedProcessBuffer, sizeof(SharedInternal));
            SharedInternal* sh = (SharedInternal*)sharedProcessBuffer;

            StaticConfig* sc = (StaticConfig*)staticInstanceBuffer;
            int windowSize = sc != null && sc->WindowSize > 0 ? sc->WindowSize : 32;
            int slotCap = sc != null && sc->SlotCapacity > 0 ? sc->SlotCapacity : NextPowerOfTwo(windowSize);
            int minResend = sc != null && sc->MinimumResendTime > 0 ? sc->MinimumResendTime : ReliableUtility.DefaultMinimumResendTime;
            int maxResend = sc != null && sc->MaximumResendTime >= minResend ? sc->MaximumResendTime : ReliableUtility.DefaultMaximumResendTime;
            int maxSlotPayload = sc != null && sc->MaxSlotPayload > 0 ? sc->MaxSlotPayload : (NetworkParameterConstants.MaxMessageSize + 64);

            sh->PublicContext.WindowSize = windowSize;
            sh->PublicContext.MinimumResendTime = minResend;
            sh->PublicContext.MaximumResendTime = maxResend;
            sh->PublicContext.RttInfo.ResendTimeout = minResend;
            sh->PublicContext.RttInfo.SmoothedRtt = minResend;

            sh->WindowSize = windowSize;
            sh->SlotCapacity = slotCap;
            sh->SlotMask = slotCap - 1;
            sh->MaxSlotPayload = maxSlotPayload;
            sh->SendSlotStride = (sizeof(SendSlotHeader) + maxSlotPayload + 7) & ~7;
            sh->RecvSlotStride = (sizeof(RecvSlotHeader) + maxSlotPayload + 7) & ~7;
            sh->SendSlotsBase = sendProcessBuffer;
            sh->RecvSlotsBase = recvProcessBuffer;
            sh->ResendScratch = sendProcessBuffer != null ? (sendProcessBuffer + (long)slotCap * sh->SendSlotStride + 64) : null;

            if (sendProcessBuffer != null && sendProcessBufferLength > 0)
                UnsafeUtility.MemClear(sendProcessBuffer, sendProcessBufferLength);
            if (recvProcessBuffer != null && recvProcessBufferLength > 0)
                UnsafeUtility.MemClear(recvProcessBuffer, recvProcessBufferLength);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int SeqDiff(ushort a, ushort b) => (short)(a - b);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static SendSlotHeader* GetSendSlot(SharedInternal* sh, ushort seq, out byte* payloadPtr)
        {
            int idx = seq & sh->SlotMask;
            byte* basePtr = sh->SendSlotsBase + (long)idx * sh->SendSlotStride;
            payloadPtr = basePtr + sizeof(SendSlotHeader);
            return (SendSlotHeader*)basePtr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static RecvSlotHeader* GetRecvSlot(SharedInternal* sh, ushort seq, out byte* payloadPtr)
        {
            int idx = seq & sh->SlotMask;
            byte* basePtr = sh->RecvSlotsBase + (long)idx * sh->RecvSlotStride;
            payloadPtr = basePtr + sizeof(RecvSlotHeader);
            return (RecvSlotHeader*)basePtr;
        }

        private static ulong BuildSackMask(SharedInternal* sh, ushort ackSeq)
        {
            ulong mask = 0;
            int maxLookahead = sh->WindowSize < 64 ? sh->WindowSize : 64;
            for (int k = 0; k < maxLookahead; k++)
            {
                ushort target = (ushort)(ackSeq + 1 + k);
                RecvSlotHeader* slot = GetRecvSlot(sh, target, out _);
                if (slot->Occupied != 0 && slot->Seq == target)
                    mask |= (1UL << k);
            }
            return mask;
        }

        private static void WriteHeader(byte* dst, byte flags, ushort seq, ushort ack, ulong ackMask)
        {
            dst[0] = flags;
            dst[1] = 0;
            *(ushort*)(dst + 2) = seq;
            *(ushort*)(dst + 4) = ack;
            *(ushort*)(dst + 6) = 0;
            *(ulong*)(dst + 8) = ackMask;
        }

        private static void ReadHeader(byte* src, out byte flags, out ushort seq, out ushort ack, out ulong ackMask)
        {
            flags = src[0];
            seq = *(ushort*)(src + 2);
            ack = *(ushort*)(src + 4);
            ackMask = *(ulong*)(src + 8);
        }

        internal static void SnapshotForRollback(byte* sharedBuf, out ushort savedNextSeq, out int savedUnacked, out int savedPacketsSent)
        {
            SharedInternal* sh = (SharedInternal*)sharedBuf;
            savedNextSeq = sh->NextSendSeq;
            savedUnacked = sh->UnackedCount;
            savedPacketsSent = sh->PublicContext.stats.PacketsSent;
        }

        internal static void RollbackSend(byte* sharedBuf, ushort savedNextSeq, int savedUnacked, int savedPacketsSent)
        {
            SharedInternal* sh = (SharedInternal*)sharedBuf;
            ushort cur = sh->NextSendSeq;
            while (cur != savedNextSeq)
            {
                cur--;
                SendSlotHeader* slot = GetSendSlot(sh, cur, out _);
                slot->Occupied = 0;
            }
            sh->NextSendSeq = savedNextSeq;
            sh->UnackedCount = savedUnacked;
            sh->PublicContext.stats.PacketsSent = savedPacketsSent;
        }

        private static int Send(
            ref NetworkPipelineContext ctx,
            ref InboundSendBuffer inboundBuffer,
            ref NetworkPipelineStage.Requests requests,
            int systemHeadersSize)
        {
            SharedInternal* sh = (SharedInternal*)ctx.internalSharedProcessBuffer;
            if (sh == null || sh->SendSlotsBase == null)
                return (int)StatusCode.NetworkStateMismatch;

            bool isUpdate = (requests & NetworkPipelineStage.Requests.Update) != 0;
            bool isResume = (requests & NetworkPipelineStage.Requests.Resume) != 0;

            if (isUpdate)
            {
                requests &= ~NetworkPipelineStage.Requests.Resume;
                if (!isResume)
                {
                    sh->ResendScanCursor = 0;
                    sh->UpdateEmittedCount = 0;
                }

                int resendTimeout = sh->PublicContext.RttInfo.ResendTimeout;
                if (resendTimeout < sh->PublicContext.MinimumResendTime)
                    resendTimeout = sh->PublicContext.MinimumResendTime;
                if (resendTimeout > sh->PublicContext.MaximumResendTime)
                    resendTimeout = sh->PublicContext.MaximumResendTime;

                int scanLimit = sh->WindowSize;
                int maxPerTick = 16; // bound burst retransmits per tick
                while (sh->ResendScanCursor < scanLimit && sh->UpdateEmittedCount < maxPerTick && sh->UnackedCount > 0)
                {
                    ushort candidateSeq = (ushort)(sh->OldestUnackedSeq + sh->ResendScanCursor);
                    sh->ResendScanCursor++;
                    if (SeqDiff(candidateSeq, sh->NextSendSeq) >= 0)
                        break;

                    SendSlotHeader* slot = GetSendSlot(sh, candidateSeq, out byte* slotPayload);
                    if (slot->Occupied == 0 || slot->Seq != candidateSeq)
                        continue;

                    if (ctx.timestamp - slot->LastSentMs >= resendTimeout)
                    {
                        byte* outBuf = sh->ResendScratch;
                        int pLen = slot->PayloadLength;
                        if (pLen > 0)
                            UnsafeUtility.MemCpy(outBuf, slotPayload, pLen);

                        byte flags = FlagHasData;
                        ushort ack = 0;
                        ulong ackMask = 0;
                        if (sh->HasReceivedAny != 0)
                        {
                            flags |= FlagHasAck;
                            ack = (ushort)(sh->NextExpectedSeq - 1);
                            ackMask = BuildSackMask(sh, ack);
                            sh->AckDirty = 0;
                        }

                        byte* hdrPtr = outBuf - HeaderSize;
                        WriteHeader(hdrPtr, flags, candidateSeq, ack, ackMask);

                        inboundBuffer.buffer = outBuf;
                        inboundBuffer.bufferLength = pLen;
                        inboundBuffer.bufferWithHeaders = hdrPtr;
                        inboundBuffer.bufferWithHeadersLength = HeaderSize + pLen;
                        inboundBuffer.headerPadding = HeaderSize;

                        slot->LastSentMs = ctx.timestamp;
                        if (slot->ResendCount < 255) slot->ResendCount++;
                        sh->PublicContext.stats.PacketsResent++;
                        sh->UpdateEmittedCount++;

                        if (sh->ResendScanCursor < scanLimit && sh->UpdateEmittedCount < maxPerTick)
                            requests |= NetworkPipelineStage.Requests.Resume;
                        return pLen;
                    }
                }

                // If no data packet was resent and we have pending ACKs, send standalone ACK frame
                if (sh->AckDirty != 0 && sh->HasReceivedAny != 0)
                {
                    byte* outBuf = sh->ResendScratch;
                    ushort ack = (ushort)(sh->NextExpectedSeq - 1);
                    ulong ackMask = BuildSackMask(sh, ack);
                    byte* hdrPtr = outBuf - HeaderSize;
                    WriteHeader(hdrPtr, FlagHasAck, 0, ack, ackMask);

                    inboundBuffer.buffer = outBuf;
                    inboundBuffer.bufferLength = 0;
                    inboundBuffer.bufferWithHeaders = hdrPtr;
                    inboundBuffer.bufferWithHeadersLength = HeaderSize;
                    inboundBuffer.headerPadding = HeaderSize;

                    sh->AckDirty = 0;
                    sh->PublicContext.stats.AcksSent++;
                    return 0;
                }

                inboundBuffer.bufferWithHeadersLength = 0;
                return 0;
            }

            // Normal send path: enforce both logical window span (prevents slot overwrite when head is lost while tail is SACKed) and unacked count
            if (SeqDiff(sh->NextSendSeq, sh->OldestUnackedSeq) >= sh->WindowSize || sh->UnackedCount >= sh->WindowSize)
            {
                return (int)StatusCode.NetworkSendQueueFull;
            }

            int payloadLen = inboundBuffer.bufferWithHeadersLength;
            if (payloadLen > sh->MaxSlotPayload)
            {
                return (int)StatusCode.NetworkPacketOverflow;
            }

            ushort seq = sh->NextSendSeq++;
            SendSlotHeader* sendSlot = GetSendSlot(sh, seq, out byte* dstPayload);
            sendSlot->Seq = seq;
            sendSlot->Occupied = 1;
            sendSlot->ResendCount = 0;
            sendSlot->PayloadLength = payloadLen;
            sendSlot->FirstSentMs = ctx.timestamp;
            sendSlot->LastSentMs = ctx.timestamp;
            if (payloadLen > 0)
                UnsafeUtility.MemCpy(dstPayload, inboundBuffer.bufferWithHeaders, payloadLen);

            sh->UnackedCount++;
            sh->PublicContext.stats.PacketsSent++;

            byte sendFlags = FlagHasData;
            ushort piggyAck = 0;
            ulong piggyMask = 0;
            if (sh->HasReceivedAny != 0)
            {
                sendFlags |= FlagHasAck;
                piggyAck = (ushort)(sh->NextExpectedSeq - 1);
                piggyMask = BuildSackMask(sh, piggyAck);
                sh->AckDirty = 0;
            }

            inboundBuffer.bufferWithHeaders -= HeaderSize;
            inboundBuffer.bufferWithHeadersLength += HeaderSize;
            inboundBuffer.headerPadding += HeaderSize;
            WriteHeader(inboundBuffer.bufferWithHeaders, sendFlags, seq, piggyAck, piggyMask);

            return inboundBuffer.bufferLength;
        }

        private static void ProcessAcks(SharedInternal* sh, ushort ack, ulong ackMask, long now)
        {
            sh->PublicContext.stats.AcksReceived++;
            if (sh->UnackedCount <= 0)
                return;

            // Ack all packets <= ack, plus any packets set in ackMask
            int checkedCount = 0;
            int limit = sh->WindowSize;
            ushort seq = sh->OldestUnackedSeq;
            while (checkedCount < limit && SeqDiff(seq, sh->NextSendSeq) < 0)
            {
                SendSlotHeader* slot = GetSendSlot(sh, seq, out _);
                if (slot->Occupied != 0 && slot->Seq == seq)
                {
                    int delta = SeqDiff(seq, ack);
                    bool isAcked = delta <= 0;
                    if (!isAcked && delta >= 1 && delta <= 64)
                    {
                        isAcked = (ackMask & (1UL << (delta - 1))) != 0;
                    }

                    if (isAcked)
                    {
                        if (slot->ResendCount == 0)
                        {
                            int rtt = (int)(now - slot->FirstSentMs);
                            if (rtt < 0) rtt = 0;
                            UpdateRtt(sh, rtt);
                        }
                        slot->Occupied = 0;
                        sh->UnackedCount--;
                    }
                }
                seq++;
                checkedCount++;
            }

            // Advance OldestUnackedSeq past freed slots
            while (SeqDiff(sh->OldestUnackedSeq, sh->NextSendSeq) < 0)
            {
                SendSlotHeader* slot = GetSendSlot(sh, sh->OldestUnackedSeq, out _);
                if (slot->Occupied != 0 && slot->Seq == sh->OldestUnackedSeq)
                    break;
                sh->OldestUnackedSeq++;
            }
        }

        private static void UpdateRtt(SharedInternal* sh, int rttMs)
        {
            ref ReliableUtility.RTTInfo rtt = ref sh->PublicContext.RttInfo;
            rtt.LastRtt = rttMs;
            if (rtt.SmoothedRtt <= 0f)
            {
                rtt.SmoothedRtt = rttMs;
                rtt.SmoothedVariance = rttMs * 0.5f;
            }
            else
            {
                float diff = rttMs - rtt.SmoothedRtt;
                if (diff < 0f) diff = -diff;
                rtt.SmoothedVariance = 0.75f * rtt.SmoothedVariance + 0.25f * diff;
                rtt.SmoothedRtt = 0.875f * rtt.SmoothedRtt + 0.125f * rttMs;
            }

            int rto = (int)(rtt.SmoothedRtt + 4f * rtt.SmoothedVariance);
            if (rto < sh->PublicContext.MinimumResendTime) rto = sh->PublicContext.MinimumResendTime;
            if (rto > sh->PublicContext.MaximumResendTime) rto = sh->PublicContext.MaximumResendTime;
            rtt.ResendTimeout = rto;
        }

        private static void Receive(
            ref NetworkPipelineContext ctx,
            ref InboundRecvBuffer inboundBuffer,
            ref NetworkPipelineStage.Requests requests,
            int systemHeadersSize)
        {
            SharedInternal* sh = (SharedInternal*)ctx.internalSharedProcessBuffer;
            if (sh == null || sh->RecvSlotsBase == null)
            {
                inboundBuffer.bufferLength = 0;
                return;
            }

            if ((requests & NetworkPipelineStage.Requests.Update) != 0)
            {
                inboundBuffer.bufferLength = 0;
                return;
            }

            // Resume draining buffered contiguous packets from reorder window
            if ((requests & NetworkPipelineStage.Requests.Resume) != 0)
            {
                requests &= ~NetworkPipelineStage.Requests.Resume;
                ushort expected = sh->NextExpectedSeq;
                RecvSlotHeader* slot = GetRecvSlot(sh, expected, out byte* slotPayload);
                if (slot->Occupied != 0 && slot->Seq == expected)
                {
                    int len = slot->PayloadLength;
                    slot->Occupied = 0;
                    sh->NextExpectedSeq++;
                    sh->HasReceivedAny = 1;
                    sh->PublicContext.stats.PacketsReceived++;

                    inboundBuffer.buffer = slotPayload;
                    inboundBuffer.bufferLength = len;

                    // Check if the next packet is ALSO buffered
                    RecvSlotHeader* nextSlot = GetRecvSlot(sh, sh->NextExpectedSeq, out _);
                    if (nextSlot->Occupied != 0 && nextSlot->Seq == sh->NextExpectedSeq)
                        requests |= NetworkPipelineStage.Requests.Resume;
                    return;
                }

                inboundBuffer.bufferLength = 0;
                return;
            }

            if (inboundBuffer.bufferLength < HeaderSize)
            {
                inboundBuffer.bufferLength = 0;
                return;
            }

            ReadHeader(inboundBuffer.buffer, out byte flags, out ushort seq, out ushort ack, out ulong ackMask);

            if ((flags & FlagHasAck) != 0)
            {
                ProcessAcks(sh, ack, ackMask, ctx.timestamp);
            }

            if ((flags & FlagHasData) == 0)
            {
                inboundBuffer.bufferLength = 0;
                return;
            }

            // Data packet arrived -> always schedule ACK reply
            sh->AckDirty = 1;

            int diff = SeqDiff(seq, sh->NextExpectedSeq);
            if (diff < 0)
            {
                sh->PublicContext.stats.PacketsDuplicated++;
                sh->PublicContext.stats.PacketsStale++;
                inboundBuffer.bufferLength = 0;
                return;
            }

            if (diff == 0)
            {
                sh->NextExpectedSeq++;
                sh->HasReceivedAny = 1;
                sh->PublicContext.stats.PacketsReceived++;
                inboundBuffer = inboundBuffer.Slice(HeaderSize);

                RecvSlotHeader* nextSlot = GetRecvSlot(sh, sh->NextExpectedSeq, out _);
                if (nextSlot->Occupied != 0 && nextSlot->Seq == sh->NextExpectedSeq)
                    requests |= NetworkPipelineStage.Requests.Resume;
                return;
            }

            if (diff < sh->WindowSize)
            {
                RecvSlotHeader* slot = GetRecvSlot(sh, seq, out byte* slotPayload);
                if (slot->Occupied != 0 && slot->Seq == seq)
                {
                    sh->PublicContext.stats.PacketsDuplicated++;
                }
                else
                {
                    int payloadLen = inboundBuffer.bufferLength - HeaderSize;
                    if (payloadLen <= sh->MaxSlotPayload)
                    {
                        slot->Seq = seq;
                        slot->Occupied = 1;
                        slot->PayloadLength = payloadLen;
                        if (payloadLen > 0)
                            UnsafeUtility.MemCpy(slotPayload, inboundBuffer.buffer + HeaderSize, payloadLen);
                        sh->PublicContext.stats.PacketsOutOfOrder++;
                    }
                    else
                    {
                        sh->PublicContext.stats.PacketsDropped++;
                    }
                }
                inboundBuffer.bufferLength = 0;
                return;
            }

            // Beyond receive window
            sh->PublicContext.stats.PacketsDropped++;
            inboundBuffer.bufferLength = 0;
        }
    }
}
