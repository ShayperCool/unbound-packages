// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace Unity.Networking.Transport
{
    [BurstCompile]
    public unsafe struct UnreliableSequencedPipelineStage : INetworkPipelineStage
    {
        public struct SequenceId
        {
            internal uint m_Value;

            public FixedString64Bytes ToFixedString()
            {
                FixedString64Bytes fs = default;
                fs.Append(m_Value);
                return fs;
            }

            public override string ToString() => m_Value.ToString();
        }

        public struct Statistics
        {
            public ulong NumPacketsSent;
            public ulong NumPacketsReceived;
            public ulong NumPacketsCulledOutOfOrder;
            public ulong NumPacketsDroppedNeverArrived;

            public double NetworkPacketLossPercent
            {
                get
                {
                    ulong total = NumPacketsReceived + NumPacketsCulledOutOfOrder + NumPacketsDroppedNeverArrived;
                    return total > 0 ? (100.0 * NumPacketsDroppedNeverArrived / total) : 0.0;
                }
            }

            public double OutOfOrderPacketLossPercent
            {
                get
                {
                    ulong total = NumPacketsReceived + NumPacketsCulledOutOfOrder + NumPacketsDroppedNeverArrived;
                    return total > 0 ? (100.0 * NumPacketsCulledOutOfOrder / total) : 0.0;
                }
            }

            public double CombinedPacketLossPercent
            {
                get
                {
                    ulong total = NumPacketsReceived + NumPacketsCulledOutOfOrder + NumPacketsDroppedNeverArrived;
                    return total > 0 ? (100.0 * (NumPacketsCulledOutOfOrder + NumPacketsDroppedNeverArrived) / total) : 0.0;
                }
            }

            public FixedString512Bytes ToFixedString()
            {
                FixedString512Bytes fs = default;
                fs.Append("Sent=");
                fs.Append(NumPacketsSent);
                fs.Append(" Recv=");
                fs.Append(NumPacketsReceived);
                fs.Append(" Culled=");
                fs.Append(NumPacketsCulledOutOfOrder);
                fs.Append(" Dropped=");
                fs.Append(NumPacketsDroppedNeverArrived);
                return fs;
            }

            public override string ToString() => ToFixedString().ToString();
        }

        private struct SendState
        {
            public ushort NextSeq;
        }

        private struct RecvState
        {
            public ushort HighestSeq;
            public byte HasReceived;
        }

        private const int HeaderSize = 2;

        private static readonly TransportFunctionPointer<NetworkPipelineStage.SendDelegate> s_Send =
            new TransportFunctionPointer<NetworkPipelineStage.SendDelegate>(Send);
        private static readonly TransportFunctionPointer<NetworkPipelineStage.ReceiveDelegate> s_Receive =
            new TransportFunctionPointer<NetworkPipelineStage.ReceiveDelegate>(Receive);
        private static readonly TransportFunctionPointer<NetworkPipelineStage.InitializeConnectionDelegate> s_Init =
            new TransportFunctionPointer<NetworkPipelineStage.InitializeConnectionDelegate>(InitializeConnection);

        public int StaticSize => 0;

        public NetworkPipelineStage StaticInitialize(byte* staticInstanceBuffer, int staticInstanceBufferLength, NetworkSettings settings)
        {
            return new NetworkPipelineStage(
                s_Receive,
                s_Send,
                s_Init,
                ReceiveCapacity: sizeof(RecvState),
                SendCapacity: sizeof(SendState),
                HeaderCapacity: HeaderSize,
                SharedStateCapacity: sizeof(Statistics),
                PayloadCapacity: 0);
        }

        private static void InitializeConnection(
            byte* staticInstanceBuffer, int staticInstanceBufferLength,
            byte* sendProcessBuffer, int sendProcessBufferLength,
            byte* recvProcessBuffer, int recvProcessBufferLength,
            byte* sharedProcessBuffer, int sharedProcessBufferLength)
        {
            if (sendProcessBuffer != null && sendProcessBufferLength >= sizeof(SendState))
                UnsafeUtility.MemClear(sendProcessBuffer, sizeof(SendState));
            if (recvProcessBuffer != null && recvProcessBufferLength >= sizeof(RecvState))
                UnsafeUtility.MemClear(recvProcessBuffer, sizeof(RecvState));
            if (sharedProcessBuffer != null && sharedProcessBufferLength >= sizeof(Statistics))
                UnsafeUtility.MemClear(sharedProcessBuffer, sizeof(Statistics));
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

            SendState* state = (SendState*)ctx.internalProcessBuffer;
            Statistics* stats = (Statistics*)ctx.internalSharedProcessBuffer;
            ushort seq = state->NextSeq++;

            ctx.header.WriteUShort(seq);
            inboundBuffer.bufferWithHeaders -= HeaderSize;
            inboundBuffer.bufferWithHeadersLength += HeaderSize;
            inboundBuffer.headerPadding += HeaderSize;

            if (stats != null)
                stats->NumPacketsSent++;

            return inboundBuffer.bufferLength;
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

            RecvState* state = (RecvState*)ctx.internalProcessBuffer;
            Statistics* stats = (Statistics*)ctx.internalSharedProcessBuffer;
            ushort seq = *(ushort*)inboundBuffer.buffer;

            if (state->HasReceived == 0)
            {
                state->HasReceived = 1;
                state->HighestSeq = seq;
                if (stats != null) stats->NumPacketsReceived++;
                inboundBuffer = inboundBuffer.Slice(HeaderSize);
                return;
            }

            short diff = (short)(seq - state->HighestSeq);
            if (diff > 0)
            {
                if (diff > 1 && stats != null)
                    stats->NumPacketsDroppedNeverArrived += (ulong)(diff - 1);
                state->HighestSeq = seq;
                if (stats != null) stats->NumPacketsReceived++;
                inboundBuffer = inboundBuffer.Slice(HeaderSize);
            }
            else
            {
                if (stats != null) stats->NumPacketsCulledOutOfOrder++;
                inboundBuffer.bufferLength = 0;
            }
        }
    }
}
