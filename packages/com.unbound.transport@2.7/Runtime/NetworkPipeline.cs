// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Unity.Collections;

namespace Unity.Networking.Transport
{
    public unsafe struct InboundRecvBuffer
    {
        public byte* buffer;
        public int bufferLength;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public InboundRecvBuffer Slice(int offset)
        {
            if (offset < 0 || offset > bufferLength)
                return default;
            return new InboundRecvBuffer
            {
                buffer = buffer + offset,
                bufferLength = bufferLength - offset
            };
        }
    }

    public unsafe struct InboundSendBuffer
    {
        public byte* buffer;
        public int bufferLength;
        public byte* bufferWithHeaders;
        public int bufferWithHeadersLength;
        public int headerPadding;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetBufferFromBufferWithHeaders()
        {
            buffer = bufferWithHeaders;
            bufferLength = bufferWithHeadersLength;
        }
    }

    public struct NetworkPipeline : IEquatable<NetworkPipeline>
    {
        internal int m_Id;

        internal NetworkPipeline(int id)
        {
            m_Id = id;
        }

        public static NetworkPipeline Null => default;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(NetworkPipeline connection) => m_Id == connection.m_Id;

        public override bool Equals(object compare) => compare is NetworkPipeline other && Equals(other);

        public override int GetHashCode() => m_Id;

        public static bool operator ==(NetworkPipeline lhs, NetworkPipeline rhs) => lhs.m_Id == rhs.m_Id;
        public static bool operator !=(NetworkPipeline lhs, NetworkPipeline rhs) => lhs.m_Id != rhs.m_Id;
    }

    public unsafe struct NetworkPipelineContext
    {
        public byte* internalProcessBuffer;
        public int internalProcessBufferLength;
        public byte* internalSharedProcessBuffer;
        public int internalSharedProcessBufferLength;
        public byte* staticInstanceBuffer;
        public int staticInstanceBufferLength;
        public DataStreamWriter header;
        public long timestamp;
        public int accumulatedHeaderCapacity;
        public int maxMessageSize;
    }

    public unsafe struct NetworkPipelineStage
    {
        [Flags]
        public enum Requests : int
        {
            None = 0,
            Resume = 1,
            Update = 2,
            SendUpdate = 4,
            Error = 8
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void InitializeConnectionDelegate(
            byte* staticInstanceBuffer,
            int staticInstanceBufferLength,
            byte* sendProcessBuffer,
            int sendProcessBufferLength,
            byte* recvProcessBuffer,
            int recvProcessBufferLength,
            byte* sharedProcessBuffer,
            int sharedProcessBufferLength);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void ReceiveDelegate(
            ref NetworkPipelineContext ctx,
            ref InboundRecvBuffer inboundBuffer,
            ref Requests requests,
            int systemHeadersSize);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate int SendDelegate(
            ref NetworkPipelineContext ctx,
            ref InboundSendBuffer inboundBuffer,
            ref Requests requests,
            int systemHeadersSize);

        public TransportFunctionPointer<ReceiveDelegate> Receive;
        public TransportFunctionPointer<SendDelegate> Send;
        public TransportFunctionPointer<InitializeConnectionDelegate> InitializeConnection;
        public readonly int ReceiveCapacity;
        public readonly int SendCapacity;
        public readonly int HeaderCapacity;
        public readonly int SharedStateCapacity;
        public readonly int PayloadCapacity;

        public NetworkPipelineStage(
            TransportFunctionPointer<ReceiveDelegate> Receive,
            TransportFunctionPointer<SendDelegate> Send,
            TransportFunctionPointer<InitializeConnectionDelegate> InitializeConnection,
            int ReceiveCapacity,
            int SendCapacity,
            int HeaderCapacity,
            int SharedStateCapacity,
            int PayloadCapacity = 0)
        {
            this.Receive = Receive;
            this.Send = Send;
            this.InitializeConnection = InitializeConnection;
            this.ReceiveCapacity = ReceiveCapacity;
            this.SendCapacity = SendCapacity;
            this.HeaderCapacity = HeaderCapacity;
            this.SharedStateCapacity = SharedStateCapacity;
            this.PayloadCapacity = PayloadCapacity;
        }
    }

    public unsafe interface INetworkPipelineStage
    {
        int StaticSize { get; }
        NetworkPipelineStage StaticInitialize(byte* staticInstanceBuffer, int staticInstanceBufferLength, NetworkSettings settings);
    }

    internal static class PipelineStageIdRegistry
    {
        private static readonly object s_Lock = new object();
        private static int s_NextId;
        private static readonly Dictionary<Type, int> s_TypeToId = new Dictionary<Type, int>(16);

        internal static class Slot<T> where T : unmanaged, INetworkPipelineStage
        {
            public static readonly int Id = Register(typeof(T));
        }

        private static int Register(Type t)
        {
            lock (s_Lock)
            {
                if (s_TypeToId.TryGetValue(t, out int existing))
                    return existing;
                int id = Interlocked.Increment(ref s_NextId);
                s_TypeToId[t] = id;
                return id;
            }
        }

        public static int GetOrRegister(Type t)
        {
            if (t == null) return 0;
            lock (s_Lock)
            {
                if (s_TypeToId.TryGetValue(t, out int existing))
                    return existing;
                int id = Interlocked.Increment(ref s_NextId);
                s_TypeToId[t] = id;
                return id;
            }
        }
    }

    public struct NetworkPipelineStageId : IEquatable<NetworkPipelineStageId>
    {
        internal int m_Id;

        internal NetworkPipelineStageId(int id)
        {
            m_Id = id;
        }

        public static NetworkPipelineStageId Get<T>() where T : unmanaged, INetworkPipelineStage
        {
            return new NetworkPipelineStageId(PipelineStageIdRegistry.Slot<T>.Id);
        }

        internal static NetworkPipelineStageId FromType(Type stageType)
        {
            return new NetworkPipelineStageId(PipelineStageIdRegistry.GetOrRegister(stageType));
        }

        public bool Equals(NetworkPipelineStageId other) => m_Id == other.m_Id;
        public override bool Equals(object other) => other is NetworkPipelineStageId id && Equals(id);
        public override int GetHashCode() => m_Id;

        public static bool operator ==(NetworkPipelineStageId lhs, NetworkPipelineStageId rhs) => lhs.m_Id == rhs.m_Id;
        public static bool operator !=(NetworkPipelineStageId lhs, NetworkPipelineStageId rhs) => lhs.m_Id != rhs.m_Id;
    }
}
