// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using Unity.Burst;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Networking.Transport.Error;
using Unity.Networking.Transport.Utilities;

namespace Unity.Networking.Transport.Utilities
{
    [Serializable]
    public struct FragmentationUtility
    {
        public struct Parameters : INetworkParameter
        {
            public int PayloadCapacity;

            public bool Validate()
            {
                return PayloadCapacity > 0;
            }
        }
    }

    public static class FragmentationStageParameterExtensions
    {
        public static ref NetworkSettings WithFragmentationStageParameters(
            this ref NetworkSettings settings,
            int payloadCapacity = 4096)
        {
            var param = new FragmentationUtility.Parameters
            {
                PayloadCapacity = payloadCapacity
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static FragmentationUtility.Parameters GetFragmentationStageParameters(this ref NetworkSettings settings)
        {
            if (settings.TryGet(out FragmentationUtility.Parameters param))
                return param;
            return new FragmentationUtility.Parameters { PayloadCapacity = 4096 };
        }
    }
}

namespace Unity.Networking.Transport
{
    [BurstCompile]
    public unsafe struct FragmentationPipelineStage : INetworkPipelineStage
    {
        private const int HeaderSize = 16;
        private const int MaxFragmentsBitsetBytes = 4096; // supports up to 32,768 fragments (> 40 MB)
        internal const int MaxFragments = MaxFragmentsBitsetBytes * 8;

        private struct StaticConfig
        {
            public int PayloadCapacity;
            public int MaxMessageSize;
        }

        internal struct SendState
        {
            public uint NextMessageId;
            public uint ActiveMessageId;
            public int TotalLength;
            public int Offset;
            public ushort FragIndex;
            public ushort FragCount;
            public int MaxFragData;
            public byte Sending;
            public int PayloadCapacity;
        }

        private struct RecvState
        {
            public uint ActiveMessageId;
            public int TotalLength;
            public int ReceivedBytes;
            public ushort ExpectedCount;
            public ushort ReceivedCount;
            public byte Active;
            public int PayloadCapacity;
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
            var frag = settings.IsCreated ? settings.GetFragmentationStageParameters() : new FragmentationUtility.Parameters { PayloadCapacity = 4096 };
            var cfg = settings.IsCreated ? settings.GetNetworkConfigParameters() : NetworkConfigParameter.Default;

            int payloadCap = frag.PayloadCapacity > 0 ? frag.PayloadCapacity : 4096;
            int maxMsg = cfg.maxMessageSize > 0 ? cfg.maxMessageSize : NetworkParameterConstants.MaxMessageSize;

            if (staticInstanceBuffer != null && staticInstanceBufferLength >= sizeof(StaticConfig))
            {
                StaticConfig* sc = (StaticConfig*)staticInstanceBuffer;
                sc->PayloadCapacity = payloadCap;
                sc->MaxMessageSize = maxMsg;
            }

            // Send buffer: SendState + copy of full payload + 1 scratch datagram buffer (with 128B front headroom)
            int sendCap = sizeof(SendState) + payloadCap + maxMsg + 256;
            // Recv buffer: RecvState + fragment received bitset + reassembly payload buffer
            int recvCap = sizeof(RecvState) + MaxFragmentsBitsetBytes + payloadCap + 64;

            return new NetworkPipelineStage(
                s_Receive,
                s_Send,
                s_Init,
                ReceiveCapacity: recvCap,
                SendCapacity: sendCap,
                HeaderCapacity: HeaderSize,
                SharedStateCapacity: 0,
                PayloadCapacity: payloadCap);
        }

        private static void InitializeConnection(
            byte* staticInstanceBuffer, int staticInstanceBufferLength,
            byte* sendProcessBuffer, int sendProcessBufferLength,
            byte* recvProcessBuffer, int recvProcessBufferLength,
            byte* sharedProcessBuffer, int sharedProcessBufferLength)
        {
            StaticConfig* sc = (StaticConfig*)staticInstanceBuffer;
            int payloadCap = sc != null && sc->PayloadCapacity > 0 ? sc->PayloadCapacity : 4096;

            if (sendProcessBuffer != null && sendProcessBufferLength >= sizeof(SendState))
            {
                UnsafeUtility.MemClear(sendProcessBuffer, sizeof(SendState));
                SendState* ss = (SendState*)sendProcessBuffer;
                ss->NextMessageId = 1;
                ss->PayloadCapacity = payloadCap;
            }

            if (recvProcessBuffer != null && recvProcessBufferLength >= sizeof(RecvState))
            {
                UnsafeUtility.MemClear(recvProcessBuffer, sizeof(RecvState) + MaxFragmentsBitsetBytes);
                RecvState* rs = (RecvState*)recvProcessBuffer;
                rs->PayloadCapacity = payloadCap;
            }
        }

        internal static void ResetSending(byte* sendProcessBuffer)
        {
            if (sendProcessBuffer != null)
            {
                SendState* ss = (SendState*)sendProcessBuffer;
                ss->Sending = 0;
            }
        }

        private static int Send(
            ref NetworkPipelineContext ctx,
            ref InboundSendBuffer inboundBuffer,
            ref NetworkPipelineStage.Requests requests,
            int systemHeadersSize)
        {
            if ((requests & NetworkPipelineStage.Requests.Update) != 0)
            {
                inboundBuffer.bufferWithHeadersLength = 0;
                return 0;
            }

            SendState* ss = (SendState*)ctx.internalProcessBuffer;
            if (ss == null)
                return (int)StatusCode.NetworkStateMismatch;

            byte* storedPayload = ctx.internalProcessBuffer + sizeof(SendState);
            byte* fragScratch = storedPayload + ss->PayloadCapacity + 128; // 128B headroom before fragScratch

            bool isResume = (requests & NetworkPipelineStage.Requests.Resume) != 0;
            requests &= ~NetworkPipelineStage.Requests.Resume;

            if (!isResume)
            {
                int totalLen = inboundBuffer.bufferWithHeadersLength;
                if (totalLen > ss->PayloadCapacity)
                    return (int)StatusCode.NetworkPacketOverflow;

                int maxFragData = ctx.maxMessageSize - systemHeadersSize - ctx.accumulatedHeaderCapacity - HeaderSize;
                if (maxFragData < 64) maxFragData = 64;

                uint msgId = ss->NextMessageId++;
                if (ss->NextMessageId == 0) ss->NextMessageId = 1;

                // Single-fragment fast path: avoid extra copy
                if (totalLen <= maxFragData)
                {
                    inboundBuffer.bufferWithHeaders -= HeaderSize;
                    inboundBuffer.bufferWithHeadersLength += HeaderSize;
                    inboundBuffer.headerPadding += HeaderSize;
                    WriteHeader(inboundBuffer.bufferWithHeaders, msgId, 0, totalLen, 0, 1);
                    return inboundBuffer.bufferLength;
                }

                // Multi-fragment: stash full payload in sendProcessBuffer
                if (totalLen > 0)
                    UnsafeUtility.MemCpy(storedPayload, inboundBuffer.bufferWithHeaders, totalLen);

                int fragCount = (totalLen + maxFragData - 1) / maxFragData;
                if (fragCount > MaxFragments)
                    return (int)StatusCode.NetworkPacketOverflow;

                ss->ActiveMessageId = msgId;
                ss->TotalLength = totalLen;
                ss->Offset = 0;
                ss->FragIndex = 0;
                ss->FragCount = (ushort)fragCount;
                ss->MaxFragData = maxFragData;
                ss->Sending = 1;
            }

            if (ss->Sending == 0)
            {
                inboundBuffer.bufferWithHeadersLength = 0;
                return 0;
            }

            int remaining = ss->TotalLength - ss->Offset;
            int chunkLen = remaining < ss->MaxFragData ? remaining : ss->MaxFragData;

            if (chunkLen > 0)
                UnsafeUtility.MemCpy(fragScratch, storedPayload + ss->Offset, chunkLen);

            byte* hdrPtr = fragScratch - HeaderSize;
            WriteHeader(hdrPtr, ss->ActiveMessageId, ss->Offset, ss->TotalLength, ss->FragIndex, ss->FragCount);

            inboundBuffer.buffer = fragScratch;
            inboundBuffer.bufferLength = chunkLen;
            inboundBuffer.bufferWithHeaders = hdrPtr;
            inboundBuffer.bufferWithHeadersLength = HeaderSize + chunkLen;
            inboundBuffer.headerPadding = HeaderSize;

            ss->Offset += chunkLen;
            ss->FragIndex++;

            if (ss->FragIndex < ss->FragCount)
            {
                requests |= NetworkPipelineStage.Requests.Resume;
            }
            else
            {
                ss->Sending = 0;
            }

            return ss->TotalLength;
        }

        private static void Receive(
            ref NetworkPipelineContext ctx,
            ref InboundRecvBuffer inboundBuffer,
            ref NetworkPipelineStage.Requests requests,
            int systemHeadersSize)
        {
            if ((requests & NetworkPipelineStage.Requests.Update) != 0)
            {
                inboundBuffer.bufferLength = 0;
                return;
            }

            if (inboundBuffer.bufferLength < HeaderSize)
            {
                inboundBuffer.bufferLength = 0;
                return;
            }

            ReadHeader(inboundBuffer.buffer, out uint msgId, out int fragOffset, out int totalLen, out ushort fragIndex, out ushort fragCount);
            int chunkLen = inboundBuffer.bufferLength - HeaderSize;

            // Single-fragment fast path
            if (fragCount == 1 && fragIndex == 0 && fragOffset == 0 && chunkLen == totalLen)
            {
                inboundBuffer = inboundBuffer.Slice(HeaderSize);
                return;
            }

            RecvState* rs = (RecvState*)ctx.internalProcessBuffer;
            if (rs == null || fragCount == 0 || fragCount > MaxFragments || fragIndex >= fragCount || totalLen < 0 || totalLen > rs->PayloadCapacity)
            {
                inboundBuffer.bufferLength = 0;
                return;
            }
            if (fragOffset < 0 || chunkLen < 0 || (long)fragOffset + chunkLen > totalLen)
            {
                inboundBuffer.bufferLength = 0;
                return;
            }

            byte* bitset = ctx.internalProcessBuffer + sizeof(RecvState);
            byte* reassemblyBuf = bitset + MaxFragmentsBitsetBytes;

            if (rs->Active == 0 || rs->ActiveMessageId != msgId)
            {
                rs->Active = 1;
                rs->ActiveMessageId = msgId;
                rs->TotalLength = totalLen;
                rs->ReceivedBytes = 0;
                rs->ExpectedCount = fragCount;
                rs->ReceivedCount = 0;
                int bitsetBytes = (fragCount + 7) >> 3;
                if (bitsetBytes > MaxFragmentsBitsetBytes) bitsetBytes = MaxFragmentsBitsetBytes;
                UnsafeUtility.MemClear(bitset, bitsetBytes);
            }
            else if (totalLen != rs->TotalLength || fragCount != rs->ExpectedCount)
            {
                inboundBuffer.bufferLength = 0;
                return;
            }

            int byteIdx = fragIndex >> 3;
            byte bitMask = (byte)(1 << (fragIndex & 7));
            if (byteIdx < MaxFragmentsBitsetBytes && (bitset[byteIdx] & bitMask) == 0)
            {
                bitset[byteIdx] |= bitMask;
                if (chunkLen > 0)
                    UnsafeUtility.MemCpy(reassemblyBuf + fragOffset, inboundBuffer.buffer + HeaderSize, chunkLen);
                rs->ReceivedBytes += chunkLen;
                rs->ReceivedCount++;
            }

            if (rs->ReceivedCount == rs->ExpectedCount && rs->ReceivedBytes == rs->TotalLength)
            {
                inboundBuffer.buffer = reassemblyBuf;
                inboundBuffer.bufferLength = rs->TotalLength;
                rs->Active = 0;
                rs->ActiveMessageId = 0;
                return;
            }

            inboundBuffer.bufferLength = 0;
        }

        private static void WriteHeader(byte* dst, uint msgId, int offset, int totalLen, ushort fragIndex, ushort fragCount)
        {
            *(uint*)(dst + 0) = msgId;
            *(int*)(dst + 4) = offset;
            *(int*)(dst + 8) = totalLen;
            *(ushort*)(dst + 12) = fragIndex;
            *(ushort*)(dst + 14) = fragCount;
        }

        private static void ReadHeader(byte* src, out uint msgId, out int offset, out int totalLen, out ushort fragIndex, out ushort fragCount)
        {
            msgId = *(uint*)(src + 0);
            offset = *(int*)(src + 4);
            totalLen = *(int*)(src + 8);
            fragIndex = *(ushort*)(src + 12);
            fragCount = *(ushort*)(src + 14);
        }
    }
}
