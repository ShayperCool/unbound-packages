// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Burst;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Networking.Transport.Utilities;

namespace Unity.Networking.Transport.Utilities
{
    public enum ApplyMode : byte
    {
        ReceivedPacketsOnly = 0,
        SentPacketsOnly = 1,
        AllPackets = 2,
        Off = 3
    }

    public static class SimulatorUtility
    {
        [Serializable]
        [StructLayout(LayoutKind.Sequential)]
        public struct Parameters : INetworkParameter
        {
            public int MaxPacketCount;
            public int MaxPacketSize;
            public uint RandomSeed;
            public ApplyMode Mode;
            public int PacketDelayMs;
            public int PacketJitterMs;
            public int PacketDropInterval;
            public int PacketDropPercentage;
            public int PacketDuplicationPercentage;
            public int FuzzFactor;
            public int FuzzOffset;

            public bool Validate()
            {
                return MaxPacketCount >= 0
                    && MaxPacketSize > 0
                    && PacketDelayMs >= 0
                    && PacketJitterMs >= 0
                    && PacketDropInterval >= 0
                    && PacketDropPercentage >= 0 && PacketDropPercentage <= 100
                    && PacketDuplicationPercentage >= 0 && PacketDuplicationPercentage <= 100
                    && FuzzFactor >= 0
                    && FuzzOffset >= 0;
            }
        }
    }

    public static class SimulatorStageParameterExtensions
    {
        public static ref NetworkSettings WithSimulatorStageParameters(
            this ref NetworkSettings settings,
            int maxPacketCount,
            int maxPacketSize = 1472,
            ApplyMode mode = ApplyMode.AllPackets,
            int packetDelayMs = 0,
            int packetJitterMs = 0,
            int packetDropInterval = 0,
            int packetDropPercentage = 0,
            int packetDuplicationPercentage = 0,
            int fuzzFactor = 0,
            int fuzzOffset = 0,
            uint randomSeed = 0)
        {
            var param = new SimulatorUtility.Parameters
            {
                MaxPacketCount = maxPacketCount,
                MaxPacketSize = maxPacketSize,
                RandomSeed = randomSeed,
                Mode = mode,
                PacketDelayMs = packetDelayMs,
                PacketJitterMs = packetJitterMs,
                PacketDropInterval = packetDropInterval,
                PacketDropPercentage = packetDropPercentage,
                PacketDuplicationPercentage = packetDuplicationPercentage,
                FuzzFactor = fuzzFactor,
                FuzzOffset = fuzzOffset
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static SimulatorUtility.Parameters GetSimulatorStageParameters(this ref NetworkSettings settings)
        {
            if (settings.TryGet(out SimulatorUtility.Parameters param))
                return param;
            return new SimulatorUtility.Parameters
            {
                MaxPacketCount = 64,
                MaxPacketSize = 1472,
                Mode = ApplyMode.AllPackets
            };
        }

        public static void ModifySimulatorStageParameters(this NetworkDriver driver, SimulatorUtility.Parameters newParams)
        {
            if (!newParams.Validate())
                throw new ArgumentException("Invalid SimulatorUtility.Parameters.");
            driver.ApplySimulatorStageParameters(newParams);
        }
    }
}

namespace Unity.Networking.Transport
{
    internal unsafe static class SimulatorStageCore
    {
        internal struct StaticState
        {
            public SimulatorUtility.Parameters Params;
            public int AllocatedPacketCount;
            public int AllocatedPacketSize;
            public byte ForceSendOnly;
        }

        internal struct DelayedSlotHeader
        {
            public long ReleaseTimeMs;
            public long EnqueueSeq;
            public int Length;
            public byte Occupied;
        }

        internal struct DirectionState
        {
            public uint RngState;
            public int PacketCounter;
            public long NextEnqueueSeq;
            public int SlotCount;
            public int MaxPacketSize;
            public int SlotStride;
            public byte* SlotsBase;
            public byte* ScratchBuffer; // has 64 bytes headroom before it
            public byte PendingDuplicate;
            public int DuplicateLength;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static uint NextRand(ref uint state)
        {
            if (state == 0) state = 0x9E3779B9u;
            uint x = state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            state = x;
            return x;
        }

        private static bool ShouldDrop(ref DirectionState ds, ref SimulatorUtility.Parameters p)
        {
            ds.PacketCounter++;
            if (p.PacketDropInterval > 0 && (ds.PacketCounter % p.PacketDropInterval) == 0)
                return true;
            if (p.PacketDropPercentage > 0 && (int)(NextRand(ref ds.RngState) % 100u) < p.PacketDropPercentage)
                return true;
            return false;
        }

        private static void ApplyFuzz(byte* buf, int len, ref DirectionState ds, ref SimulatorUtility.Parameters p)
        {
            if (p.FuzzFactor <= 0 || len <= p.FuzzOffset)
                return;
            for (int i = p.FuzzOffset; i < len; i++)
            {
                if ((int)(NextRand(ref ds.RngState) % 100u) < p.FuzzFactor)
                    buf[i] ^= (byte)(NextRand(ref ds.RngState) & 0xFFu);
            }
        }

        private static int ComputeDelay(ref DirectionState ds, ref SimulatorUtility.Parameters p)
        {
            int delay = p.PacketDelayMs;
            if (p.PacketJitterMs > 0)
            {
                int range = p.PacketJitterMs * 2 + 1;
                int offset = (int)(NextRand(ref ds.RngState) % (uint)range) - p.PacketJitterMs;
                delay += offset;
            }
            return delay < 0 ? 0 : delay;
        }

        public static void InitDirection(byte* buf, int bufLen, int slotCount, int maxPacketSize, uint seed)
        {
            if (buf == null || bufLen < sizeof(DirectionState)) return;
            UnsafeUtility.MemClear(buf, bufLen);
            DirectionState* ds = (DirectionState*)buf;
            ds->RngState = seed != 0 ? seed : 0xA341316Cu;
            ds->SlotCount = slotCount;
            ds->MaxPacketSize = maxPacketSize;
            ds->SlotStride = (sizeof(DelayedSlotHeader) + maxPacketSize + 7) & ~7;
            ds->SlotsBase = buf + ((sizeof(DirectionState) + 7) & ~7);
            ds->ScratchBuffer = ds->SlotsBase + (long)slotCount * ds->SlotStride + 64;
        }

        public static int CalcDirectionCapacity(int slotCount, int maxPacketSize)
        {
            int stride = (sizeof(DelayedSlotHeader) + maxPacketSize + 7) & ~7;
            return ((sizeof(DirectionState) + 7) & ~7) + slotCount * stride + maxPacketSize + 128;
        }

        private static bool TryEnqueueDelayed(DirectionState* ds, byte* data, int len, long releaseTimeMs)
        {
            if (ds->SlotCount <= 0 || len > ds->MaxPacketSize)
                return false;
            for (int i = 0; i < ds->SlotCount; i++)
            {
                byte* slotPtr = ds->SlotsBase + (long)i * ds->SlotStride;
                DelayedSlotHeader* hdr = (DelayedSlotHeader*)slotPtr;
                if (hdr->Occupied == 0)
                {
                    hdr->Occupied = 1;
                    hdr->ReleaseTimeMs = releaseTimeMs;
                    hdr->EnqueueSeq = ds->NextEnqueueSeq++;
                    hdr->Length = len;
                    if (len > 0)
                        UnsafeUtility.MemCpy(slotPtr + sizeof(DelayedSlotHeader), data, len);
                    return true;
                }
            }
            return false;
        }

        private static bool TryPopReady(DirectionState* ds, long now, out byte* outData, out int outLen, out bool moreReady)
        {
            outData = null;
            outLen = 0;
            moreReady = false;

            int bestIdx = -1;
            long bestRelease = long.MaxValue;
            long bestSeq = long.MaxValue;
            int readyCount = 0;

            for (int i = 0; i < ds->SlotCount; i++)
            {
                byte* slotPtr = ds->SlotsBase + (long)i * ds->SlotStride;
                DelayedSlotHeader* hdr = (DelayedSlotHeader*)slotPtr;
                if (hdr->Occupied == 0 || hdr->ReleaseTimeMs > now)
                    continue;
                readyCount++;
                // Strict FIFO tie-breaking on EnqueueSeq when ReleaseTimeMs equal!
                if (hdr->ReleaseTimeMs < bestRelease ||
                    (hdr->ReleaseTimeMs == bestRelease && hdr->EnqueueSeq < bestSeq))
                {
                    bestRelease = hdr->ReleaseTimeMs;
                    bestSeq = hdr->EnqueueSeq;
                    bestIdx = i;
                }
            }

            if (bestIdx < 0)
                return false;

            byte* chosen = ds->SlotsBase + (long)bestIdx * ds->SlotStride;
            DelayedSlotHeader* chHdr = (DelayedSlotHeader*)chosen;
            outLen = chHdr->Length;
            outData = ds->ScratchBuffer;
            if (outLen > 0)
                UnsafeUtility.MemCpy(outData, chosen + sizeof(DelayedSlotHeader), outLen);
            chHdr->Occupied = 0;
            moreReady = readyCount > 1;
            return true;
        }

        public static int Send(
            ref NetworkPipelineContext ctx,
            ref InboundSendBuffer inboundBuffer,
            ref NetworkPipelineStage.Requests requests,
            int systemHeadersSize)
        {
            StaticState* st = (StaticState*)ctx.staticInstanceBuffer;
            DirectionState* ds = (DirectionState*)ctx.internalProcessBuffer;
            if (st == null || ds == null)
                return inboundBuffer.bufferLength;

            bool isUpdate = (requests & NetworkPipelineStage.Requests.Update) != 0;
            bool isResume = (requests & NetworkPipelineStage.Requests.Resume) != 0;
            requests &= ~NetworkPipelineStage.Requests.Resume;

            if (isUpdate)
            {
                if (TryPopReady(ds, ctx.timestamp, out byte* outData, out int outLen, out bool moreReady))
                {
                    inboundBuffer.buffer = outData;
                    inboundBuffer.bufferLength = outLen;
                    inboundBuffer.bufferWithHeaders = outData;
                    inboundBuffer.bufferWithHeadersLength = outLen;
                    inboundBuffer.headerPadding = 0;
                    if (moreReady)
                        requests |= NetworkPipelineStage.Requests.Resume;
                    return outLen;
                }
                inboundBuffer.bufferWithHeadersLength = 0;
                return 0;
            }

            if (isResume && ds->PendingDuplicate != 0)
            {
                ds->PendingDuplicate = 0;
                int dupLen = ds->DuplicateLength;
                inboundBuffer.buffer = ds->ScratchBuffer;
                inboundBuffer.bufferLength = dupLen;
                inboundBuffer.bufferWithHeaders = ds->ScratchBuffer;
                inboundBuffer.bufferWithHeadersLength = dupLen;
                inboundBuffer.headerPadding = 0;
                return dupLen;
            }

            ApplyMode mode = st->ForceSendOnly != 0 ? ApplyMode.SentPacketsOnly : st->Params.Mode;
            if (mode == ApplyMode.Off || mode == ApplyMode.ReceivedPacketsOnly)
                return inboundBuffer.bufferLength;

            if (ShouldDrop(ref *ds, ref st->Params))
            {
                inboundBuffer.bufferWithHeadersLength = 0;
                return inboundBuffer.bufferLength;
            }

            ApplyFuzz(inboundBuffer.bufferWithHeaders, inboundBuffer.bufferWithHeadersLength, ref *ds, ref st->Params);

            bool dup = st->Params.PacketDuplicationPercentage > 0
                && (int)(NextRand(ref ds->RngState) % 100u) < st->Params.PacketDuplicationPercentage;

            int delay = ComputeDelay(ref *ds, ref st->Params);
            if (delay > 0)
            {
                long releaseAt = ctx.timestamp + delay;
                if (dup)
                    TryEnqueueDelayed(ds, inboundBuffer.bufferWithHeaders, inboundBuffer.bufferWithHeadersLength, releaseAt);
                if (TryEnqueueDelayed(ds, inboundBuffer.bufferWithHeaders, inboundBuffer.bufferWithHeadersLength, releaseAt))
                {
                    inboundBuffer.bufferWithHeadersLength = 0;
                }
                return inboundBuffer.bufferLength;
            }

            if (dup && inboundBuffer.bufferWithHeadersLength <= ds->MaxPacketSize)
            {
                UnsafeUtility.MemCpy(ds->ScratchBuffer, inboundBuffer.bufferWithHeaders, inboundBuffer.bufferWithHeadersLength);
                ds->DuplicateLength = inboundBuffer.bufferWithHeadersLength;
                ds->PendingDuplicate = 1;
                requests |= NetworkPipelineStage.Requests.Resume;
            }

            return inboundBuffer.bufferLength;
        }

        public static void Receive(
            ref NetworkPipelineContext ctx,
            ref InboundRecvBuffer inboundBuffer,
            ref NetworkPipelineStage.Requests requests,
            int systemHeadersSize)
        {
            StaticState* st = (StaticState*)ctx.staticInstanceBuffer;
            DirectionState* ds = (DirectionState*)ctx.internalProcessBuffer;
            if (st == null || ds == null)
                return;

            bool isUpdate = (requests & NetworkPipelineStage.Requests.Update) != 0;
            bool isResume = (requests & NetworkPipelineStage.Requests.Resume) != 0;
            requests &= ~NetworkPipelineStage.Requests.Resume;

            if (isUpdate)
            {
                if (TryPopReady(ds, ctx.timestamp, out byte* outData, out int outLen, out bool moreReady))
                {
                    inboundBuffer.buffer = outData;
                    inboundBuffer.bufferLength = outLen;
                    if (moreReady)
                        requests |= NetworkPipelineStage.Requests.Resume;
                    return;
                }
                inboundBuffer.bufferLength = 0;
                return;
            }

            if (isResume && ds->PendingDuplicate != 0)
            {
                ds->PendingDuplicate = 0;
                inboundBuffer.buffer = ds->ScratchBuffer;
                inboundBuffer.bufferLength = ds->DuplicateLength;
                return;
            }

            ApplyMode mode = st->ForceSendOnly != 0 ? ApplyMode.SentPacketsOnly : st->Params.Mode;
            if (mode == ApplyMode.Off || mode == ApplyMode.SentPacketsOnly)
                return;

            if (ShouldDrop(ref *ds, ref st->Params))
            {
                inboundBuffer.bufferLength = 0;
                return;
            }

            ApplyFuzz(inboundBuffer.buffer, inboundBuffer.bufferLength, ref *ds, ref st->Params);

            bool dup = st->Params.PacketDuplicationPercentage > 0
                && (int)(NextRand(ref ds->RngState) % 100u) < st->Params.PacketDuplicationPercentage;

            int delay = ComputeDelay(ref *ds, ref st->Params);
            if (delay > 0)
            {
                long releaseAt = ctx.timestamp + delay;
                if (dup)
                    TryEnqueueDelayed(ds, inboundBuffer.buffer, inboundBuffer.bufferLength, releaseAt);
                if (TryEnqueueDelayed(ds, inboundBuffer.buffer, inboundBuffer.bufferLength, releaseAt))
                {
                    inboundBuffer.bufferLength = 0;
                }
                return;
            }

            if (dup && inboundBuffer.bufferLength <= ds->MaxPacketSize)
            {
                UnsafeUtility.MemCpy(ds->ScratchBuffer, inboundBuffer.buffer, inboundBuffer.bufferLength);
                ds->DuplicateLength = inboundBuffer.bufferLength;
                ds->PendingDuplicate = 1;
                requests |= NetworkPipelineStage.Requests.Resume;
            }
        }
    }

    [BurstCompile]
    public unsafe struct SimulatorPipelineStage : INetworkPipelineStage
    {
        private static readonly TransportFunctionPointer<NetworkPipelineStage.SendDelegate> s_Send =
            new TransportFunctionPointer<NetworkPipelineStage.SendDelegate>(SimulatorStageCore.Send);
        private static readonly TransportFunctionPointer<NetworkPipelineStage.ReceiveDelegate> s_Receive =
            new TransportFunctionPointer<NetworkPipelineStage.ReceiveDelegate>(SimulatorStageCore.Receive);
        private static readonly TransportFunctionPointer<NetworkPipelineStage.InitializeConnectionDelegate> s_Init =
            new TransportFunctionPointer<NetworkPipelineStage.InitializeConnectionDelegate>(InitializeConnection);

        public int StaticSize => sizeof(SimulatorStageCore.StaticState);

        public NetworkPipelineStage StaticInitialize(byte* staticInstanceBuffer, int staticInstanceBufferLength, NetworkSettings settings)
        {
            var sim = settings.IsCreated ? settings.GetSimulatorStageParameters() : new SimulatorUtility.Parameters
            {
                MaxPacketCount = 64,
                MaxPacketSize = 1472,
                Mode = ApplyMode.AllPackets
            };
            int slotCount = sim.MaxPacketCount > 0 ? sim.MaxPacketCount : 0;
            int maxPkt = sim.MaxPacketSize > 0 ? sim.MaxPacketSize : 1472;

            if (staticInstanceBuffer != null && staticInstanceBufferLength >= sizeof(SimulatorStageCore.StaticState))
            {
                SimulatorStageCore.StaticState* st = (SimulatorStageCore.StaticState*)staticInstanceBuffer;
                st->Params = sim;
                st->AllocatedPacketCount = slotCount;
                st->AllocatedPacketSize = maxPkt;
                st->ForceSendOnly = 0;
            }

            int dirCap = SimulatorStageCore.CalcDirectionCapacity(slotCount, maxPkt);
            return new NetworkPipelineStage(
                s_Receive,
                s_Send,
                s_Init,
                ReceiveCapacity: dirCap,
                SendCapacity: dirCap,
                HeaderCapacity: 0,
                SharedStateCapacity: 0,
                PayloadCapacity: 0);
        }

        private static void InitializeConnection(
            byte* staticInstanceBuffer, int staticInstanceBufferLength,
            byte* sendProcessBuffer, int sendProcessBufferLength,
            byte* recvProcessBuffer, int recvProcessBufferLength,
            byte* sharedProcessBuffer, int sharedProcessBufferLength)
        {
            SimulatorStageCore.StaticState* st = (SimulatorStageCore.StaticState*)staticInstanceBuffer;
            int slotCount = st != null ? st->AllocatedPacketCount : 64;
            int maxPkt = st != null ? st->AllocatedPacketSize : 1472;
            uint seed = st != null ? st->Params.RandomSeed : 0u;

            SimulatorStageCore.InitDirection(sendProcessBuffer, sendProcessBufferLength, slotCount, maxPkt, seed ^ 0x13579BDFu);
            SimulatorStageCore.InitDirection(recvProcessBuffer, recvProcessBufferLength, slotCount, maxPkt, seed ^ 0x2468ACE0u);
        }
    }

    [Obsolete("Use SimulatorPipelineStage with an ApplyMode set for sending instead.")]
    [BurstCompile]
    public unsafe struct SimulatorPipelineStageInSend : INetworkPipelineStage
    {
        private static readonly TransportFunctionPointer<NetworkPipelineStage.SendDelegate> s_Send =
            new TransportFunctionPointer<NetworkPipelineStage.SendDelegate>(SimulatorStageCore.Send);
        private static readonly TransportFunctionPointer<NetworkPipelineStage.ReceiveDelegate> s_Receive =
            new TransportFunctionPointer<NetworkPipelineStage.ReceiveDelegate>(SimulatorStageCore.Receive);
        private static readonly TransportFunctionPointer<NetworkPipelineStage.InitializeConnectionDelegate> s_Init =
            new TransportFunctionPointer<NetworkPipelineStage.InitializeConnectionDelegate>(InitializeConnection);

        public int StaticSize => sizeof(SimulatorStageCore.StaticState);

        public NetworkPipelineStage StaticInitialize(byte* staticInstanceBuffer, int staticInstanceBufferLength, NetworkSettings settings)
        {
            var sim = settings.IsCreated ? settings.GetSimulatorStageParameters() : new SimulatorUtility.Parameters
            {
                MaxPacketCount = 64,
                MaxPacketSize = 1472,
                Mode = ApplyMode.SentPacketsOnly
            };
            int slotCount = sim.MaxPacketCount > 0 ? sim.MaxPacketCount : 0;
            int maxPkt = sim.MaxPacketSize > 0 ? sim.MaxPacketSize : 1472;

            if (staticInstanceBuffer != null && staticInstanceBufferLength >= sizeof(SimulatorStageCore.StaticState))
            {
                SimulatorStageCore.StaticState* st = (SimulatorStageCore.StaticState*)staticInstanceBuffer;
                st->Params = sim;
                st->AllocatedPacketCount = slotCount;
                st->AllocatedPacketSize = maxPkt;
                st->ForceSendOnly = 1;
            }

            int dirCap = SimulatorStageCore.CalcDirectionCapacity(slotCount, maxPkt);
            return new NetworkPipelineStage(
                s_Receive,
                s_Send,
                s_Init,
                ReceiveCapacity: dirCap,
                SendCapacity: dirCap,
                HeaderCapacity: 0,
                SharedStateCapacity: 0,
                PayloadCapacity: 0);
        }

        private static void InitializeConnection(
            byte* staticInstanceBuffer, int staticInstanceBufferLength,
            byte* sendProcessBuffer, int sendProcessBufferLength,
            byte* recvProcessBuffer, int recvProcessBufferLength,
            byte* sharedProcessBuffer, int sharedProcessBufferLength)
        {
            SimulatorStageCore.StaticState* st = (SimulatorStageCore.StaticState*)staticInstanceBuffer;
            int slotCount = st != null ? st->AllocatedPacketCount : 64;
            int maxPkt = st != null ? st->AllocatedPacketSize : 1472;
            uint seed = st != null ? st->Params.RandomSeed : 0u;

            SimulatorStageCore.InitDirection(sendProcessBuffer, sendProcessBufferLength, slotCount, maxPkt, seed ^ 0x13579BDFu);
            SimulatorStageCore.InitDirection(recvProcessBuffer, recvProcessBufferLength, slotCount, maxPkt, seed ^ 0x2468ACE0u);
        }
    }
}
