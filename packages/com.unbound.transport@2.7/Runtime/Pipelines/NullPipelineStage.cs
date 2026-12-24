// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using Unity.Burst;

namespace Unity.Networking.Transport
{
    [BurstCompile]
    public unsafe struct NullPipelineStage : INetworkPipelineStage
    {
        private static readonly TransportFunctionPointer<NetworkPipelineStage.SendDelegate> s_Send =
            new TransportFunctionPointer<NetworkPipelineStage.SendDelegate>(Send);
        private static readonly TransportFunctionPointer<NetworkPipelineStage.ReceiveDelegate> s_Receive =
            new TransportFunctionPointer<NetworkPipelineStage.ReceiveDelegate>(Receive);
        private static readonly TransportFunctionPointer<NetworkPipelineStage.InitializeConnectionDelegate> s_Init =
            new TransportFunctionPointer<NetworkPipelineStage.InitializeConnectionDelegate>(InitializeConnection);

        public int StaticSize => 0;

        public NetworkPipelineStage StaticInitialize(byte* staticInstanceBuffer, int staticInstanceBufferLength, NetworkSettings netParams)
        {
            return new NetworkPipelineStage(
                s_Receive,
                s_Send,
                s_Init,
                ReceiveCapacity: 0,
                SendCapacity: 0,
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
            }
        }
    }
}
