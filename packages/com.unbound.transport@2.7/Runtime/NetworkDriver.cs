// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Networking.Transport.Analytics;
using Unity.Networking.Transport.Error;
using Unity.Networking.Transport.Relay;
using Unity.Networking.Transport.TLS;
using Unity.Networking.Transport.Utilities;

namespace Unity.Networking.Transport
{
    internal static unsafe class NetworkInterfaceVTableRegistry
    {
        internal sealed class Ops
        {
            public delegate int InitFn(void* iface, ref NetworkSettings settings, ref int padding);
            public delegate int BindFn(void* iface, NetworkEndpoint ep);
            public delegate int ListenFn(void* iface);
            public delegate NetworkEndpoint LocalEpFn(void* iface);
            public delegate JobHandle RecvFn(void* iface, ref ReceiveJobArguments args, JobHandle dep);
            public delegate JobHandle SendFn(void* iface, ref SendJobArguments args, JobHandle dep);
            public delegate void DisposeFn(void* iface);

            public InitFn Init;
            public BindFn Bind;
            public ListenFn Listen;
            public LocalEpFn GetLocalEndpoint;
            public RecvFn ScheduleReceive;
            public SendFn ScheduleSend;
            public DisposeFn Dispose;
            public bool HandlesOwnTls;
        }

        private static readonly object s_Lock = new object();
        private static Ops[] s_Ops = new Ops[16];
        private static int s_Count;

        internal static class Slot<N> where N : unmanaged, INetworkInterface
        {
            public static readonly int Id = Register();

            private static int Register()
            {
                var ops = new Ops
                {
                    Init = (void* p, ref NetworkSettings s, ref int pad) => ((N*)p)->Initialize(ref s, ref pad),
                    Bind = (void* p, NetworkEndpoint ep) => ((N*)p)->Bind(ep),
                    Listen = (void* p) => ((N*)p)->Listen(),
                    GetLocalEndpoint = (void* p) => ((N*)p)->LocalEndpoint,
                    ScheduleReceive = (void* p, ref ReceiveJobArguments args, JobHandle dep) => ((N*)p)->ScheduleReceive(ref args, dep),
                    ScheduleSend = (void* p, ref SendJobArguments args, JobHandle dep) => ((N*)p)->ScheduleSend(ref args, dep),
                    Dispose = (void* p) => ((N*)p)->Dispose(),
                    HandlesOwnTls = typeof(N) == typeof(WebSocketNetworkInterface)
                };
                lock (s_Lock)
                {
                    int id = ++s_Count;
                    if (id >= s_Ops.Length)
                        Array.Resize(ref s_Ops, s_Ops.Length * 2);
                    s_Ops[id] = ops;
                    return id;
                }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetId<N>() where N : unmanaged, INetworkInterface => Slot<N>.Id;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Ops Get(int id) => s_Ops[id];
    }

    internal static unsafe class DriverStateRegistry
    {
        private static readonly object s_Lock = new object();
        private static IntPtr[] s_Drivers = new IntPtr[64];

        public static ushort Register(NetworkDriver.DriverState* st)
        {
            lock (s_Lock)
            {
                for (int i = 1; i < s_Drivers.Length; i++)
                {
                    if (s_Drivers[i] == IntPtr.Zero)
                    {
                        s_Drivers[i] = (IntPtr)st;
                        return (ushort)i;
                    }
                }
                int oldLen = s_Drivers.Length;
                if (oldLen >= 65535)
                    throw new InvalidOperationException("Maximum concurrent NetworkDriver instances exceeded.");
                int newLen = oldLen * 2;
                if (newLen > 65535) newLen = 65535;
                Array.Resize(ref s_Drivers, newLen);
                s_Drivers[oldLen] = (IntPtr)st;
                return (ushort)oldLen;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static NetworkDriver.DriverState* Resolve(ushort id)
        {
            if (id == 0) return null;
            IntPtr[] table = Volatile.Read(ref s_Drivers);
            if (id >= table.Length) return null;
            return (NetworkDriver.DriverState*)Volatile.Read(ref table[id]);
        }

        public static void Unregister(ushort id)
        {
            if (id == 0) return;
            lock (s_Lock)
            {
                if (id < s_Drivers.Length)
                    Volatile.Write(ref s_Drivers[id], IntPtr.Zero);
            }
        }
    }

    public unsafe struct NetworkDriver : IDisposable
    {
        internal const int SystemHeaderSize = 6; // [magic|type:1][sessionId:4][pipelineId:1]
        private const byte ProtocolMagicMask = 0xF0;
        private const byte ProtocolMagic = 0xA0;
        private const byte PacketTypeMask = 0x0F;

        private const byte PktConnectionRequest = 1;
        private const byte PktConnectionAccept = 2;
        private const byte PktDisconnect = 3;
        private const byte PktHeartbeatPing = 4;
        private const byte PktHeartbeatPong = 5;
        private const byte PktData = 6;
        private const byte PktSecureConnectRequest = 7;
        private const byte PktSecureConnectAccept = 8;
        private const byte PktSecureConnectReject = 9;
        private const byte PktSecureEncrypted = 10;

        private const int MaxPipelines = 16;
        private const int MaxStagesPerPipeline = 8;
        private const int MaxRegisteredStages = 32;
        private const int MaxInFlightSendHandles = 64;
        private const int MaxStageResumeIterations = 65536;

        internal struct RegisteredStage
        {
            public NetworkPipelineStageId StageId;
            public NetworkPipelineStage Stage;
            public byte* StaticBuffer;
            public int StaticBufferLength;
        }

        internal struct PipelineDefinition
        {
            public int StageCount;
            public fixed int StageRegIndices[MaxStagesPerPipeline];
            public int TotalHeaderCapacity;
            public int PayloadCapacity;
        }

        internal struct ConnStageBuffers
        {
            public byte* SendBuf;
            public int SendLen;
            public byte* RecvBuf;
            public int RecvLen;
            public byte* SharedBuf;
            public int SharedLen;
        }

        internal struct ConnectionSlot
        {
            public NetworkConnection.State State;
            public int Version;
            public uint SessionId;
            public uint ClientNonce;
            public NetworkEndpoint RemoteEndpoint;
            public long LastSendMs;
            public long LastRecvMs;
            public long LastConnectAttemptMs;
            public int ConnectAttempts;
            public byte PendingDisconnect;
            public byte DisconnectReasonByte;
            public byte IsClientSide;
            public byte IsSecureEstablished;
            public int QueuedEventCount;
            public int EventListHead;
            public int EventListTail;

            public byte* ConnectPayload;
            public int ConnectPayloadLen;

            // Flattened per-pipeline, per-stage buffers: index = (pipeId - 1) * MaxStagesPerPipeline + stageSlot
            public ConnStageBuffers* PipelineBuffers;
            public int AllocatedPipelines;

            // Latency tracking
            public uint LatencySamples;
            public uint LatencyMin;
            public uint LatencyMax;
            public uint LatencyCurrent;
            public float LatencySmoothed;
            public double LatencySum;
            public double LatencySumSq;
        }

        internal struct EventEntry
        {
            public NetworkEvent.Type Type;
            public NetworkConnection Connection;
            public NetworkPipeline Pipeline;
            public int DataOffset;
            public int DataLength;
            public int NextGlobal;
            public int PrevGlobal;
            public int NextForConn;
            public byte Active;
        }

        internal struct SessionMapEntry
        {
            public uint SessionId;
            public int SlotIdx;
            public byte State; // 0=empty, 1=occupied, 2=tombstone
        }

        internal struct SendHandle
        {
            public DriverState* Driver;
            public NetworkConnection Connection;
            public NetworkPipeline Pipeline;
            public byte* Buffer;
            public int BufferCapacity;
            public int HeaderHeadroom;
            public int PayloadCapacity;
            public int State; // 0=Free, 1=Writing, 2=Completing
            public long Generation;
            public long ActiveToken;
        }

        internal struct DriverDelayedPacket
        {
            public NetworkEndpoint Endpoint;
            public long ReleaseTimeMs;
            public int Length;
            public byte Occupied;
        }

        internal struct BandwidthTracker
        {
            public long WindowStartMs;
            public ulong WindowBytes;
            public ulong SampleCount;
            public double SumBytesPerSec;
            public float MinBytesPerSec;
            public float MaxBytesPerSec;
            public float MaxBurstBytes;
            public float CurrentBytesPerSec;

            public void Record(ulong bytes, long nowMs, ref BandwidthStatistics dst)
            {
                if (WindowStartMs == 0)
                    WindowStartMs = nowMs;

                WindowBytes += bytes;
                if (bytes > MaxBurstBytes) MaxBurstBytes = bytes;

                long elapsed = nowMs - WindowStartMs;
                if (elapsed >= 1000)
                {
                    float rate = (float)(WindowBytes * 1000.0 / elapsed);
                    CurrentBytesPerSec = rate;
                    if (SampleCount == 0 || rate < MinBytesPerSec) MinBytesPerSec = rate;
                    if (rate > MaxBytesPerSec) MaxBytesPerSec = rate;
                    SampleCount++;
                    SumBytesPerSec += rate;
                    WindowBytes = 0;
                    WindowStartMs = nowMs;
                }
                else if (SampleCount == 0 && WindowBytes > 0)
                {
                    CurrentBytesPerSec = WindowBytes;
                    if (WindowBytes > MaxBytesPerSec) MaxBytesPerSec = WindowBytes;
                }

                dst.Current = CurrentBytesPerSec;
                dst.Minimum = SampleCount > 0 ? MinBytesPerSec : CurrentBytesPerSec;
                dst.Maximum = MaxBytesPerSec;
                dst.MaximumBurst = MaxBurstBytes;
                dst.Mean = SampleCount > 0 ? (float)(SumBytesPerSec / SampleCount) : CurrentBytesPerSec;
            }
        }

        internal struct DriverState
        {
            public ushort RegistryId;
            public void* InterfacePtr;
            public int InterfaceOpsId;
            public int PacketPadding;

            public NetworkSettings Settings;
            public NetworkConfigParameter Config;
            public NetworkSimulatorParameter DriverSimulator;
            public byte HasDriverSimulator;
            public uint DriverSimRng;
            public DriverDelayedPacket* DriverSimDelayMeta;
            public byte* DriverSimDelayData;
            public int DriverSimDelayCapacity;
            public int DriverSimDelaySlotSize;
            public RelayConnectionStatus RelayStatus;

            // Optional driver-level secure protocol (UDP/IPC DTLS-like authenticated AES-GCM)
            public int SecureContextHandle;
            public byte UsesDriverCrypto;

            public PacketsQueue ReceiveQueue;
            public PacketsQueue SendQueue;
            public OperationResult ReceiveResult;

            public byte Bound;
            public byte Listening;
            public int ReceiveErrorCode;
            public uint NextSessionId;
            public uint NextNonce;
            public long FixedClockMs;

            // Server accept payload
            public byte* AcceptPayload;
            public int AcceptPayloadLen;

            // Registered stages
            public RegisteredStage* Stages;
            public int StageCount;

            // Created pipelines (1-based: index 0 is pipeline ID 1)
            public PipelineDefinition* Pipelines;
            public int PipelineCount;

            // Connections + O(1) SessionId open-addressed hash table
            public ConnectionSlot* Connections;
            public int ConnectionCapacity;
            public SessionMapEntry* SessionMap;
            public int SessionMapCapacity;
            public int SessionMapLiveCount;
            public int SessionMapTombstones;

            // Pending accept queue (connection indices)
            public int* AcceptQueue;
            public int AcceptHead;
            public int AcceptTail;
            public int AcceptCount;
            public int AcceptCapacity;

            // O(1) pooled event queue with global doubly-linked list + per-connection singly-linked lists
            public EventEntry* Events;
            public int EventCapacity;
            public int EventGlobalHead;
            public int EventGlobalTail;
            public int EventFreeHead;
            public int EventActiveCount;
            public byte* EventDataSlab;
            public int EventDataWritePos;
            public int EventDataCapacity;

            // Send handle pool
            public SendHandle* SendHandles;
            public int SpinLock;

            // Statistics
            public DriverStatistics Stats;
            public BandwidthTracker RxBwTracker;
            public BandwidthTracker TxBwTracker;
            public ulong RxQueueSamples;
            public ulong RxQueueSum;
            public ulong TxQueueSamples;
            public ulong TxQueueSum;

            // Scratch buffer for temp framing / crypto
            public byte* TempScratch;
            public int TempScratchCapacity;
        }

        [NativeDisableUnsafePtrRestriction]
        internal DriverState* m_State;

        public bool IsCreated
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => m_State != null;
        }

        public bool Bound => m_State != null && m_State->Bound != 0;
        public bool Listening => m_State != null && m_State->Listening != 0;
        public int ReceiveErrorCode => m_State != null ? m_State->ReceiveErrorCode : 0;
        public NetworkSettings CurrentSettings => m_State != null ? m_State->Settings.AsReadOnly() : default;

        [Obsolete("Use NetworkDriver.Create(INetworkInterface networkInterface) instead.", true)]
        public NetworkDriver(INetworkInterface netIf)
        {
            throw new NotSupportedException("Use NetworkDriver.Create(networkInterface) instead.");
        }

        [Obsolete("Use NetworkDriver.Create(INetworkInterface networkInterface, NetworkSettings settings) instead.", true)]
        public NetworkDriver(INetworkInterface netIf, NetworkSettings settings)
        {
            throw new NotSupportedException("Use NetworkDriver.Create(networkInterface, settings) instead.");
        }

        public static NetworkDriver Create()
        {
            var settings = new NetworkSettings(Allocator.Temp);
            try
            {
                return Create(settings);
            }
            finally
            {
                settings.Dispose();
            }
        }

        public static NetworkDriver Create(NetworkSettings settings)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var iface = new WebSocketNetworkInterface();
            return Create(ref iface, settings);
#else
            var iface = new UDPNetworkInterface();
            return Create(ref iface, settings);
#endif
        }

        public static NetworkDriver Create<N>(N networkInterface) where N : unmanaged, INetworkInterface
        {
            return Create(ref networkInterface);
        }

        public static NetworkDriver Create<N>(ref N networkInterface) where N : unmanaged, INetworkInterface
        {
            var settings = new NetworkSettings(Allocator.Temp);
            try
            {
                return Create(ref networkInterface, settings);
            }
            finally
            {
                settings.Dispose();
            }
        }

        public static NetworkDriver Create<N>(N networkInterface, NetworkSettings settings) where N : unmanaged, INetworkInterface
        {
            return Create(ref networkInterface, settings);
        }

        public static NetworkDriver Create<N>(ref N networkInterface, NetworkSettings settings) where N : unmanaged, INetworkInterface
        {
            DriverState* st = (DriverState*)UnsafeUtility.Malloc(sizeof(DriverState), UnsafeUtility.AlignOf<DriverState>(), Allocator.Persistent);
            UnsafeUtility.MemClear(st, sizeof(DriverState));

            st->RegistryId = DriverStateRegistry.Register(st);
            st->Settings = settings.IsCreated ? settings.Clone(Allocator.Persistent) : new NetworkSettings(Allocator.Persistent);
            st->Config = st->Settings.GetNetworkConfigParameters();
            if (st->Config.maxMessageSize < 508) st->Config.maxMessageSize = NetworkParameterConstants.MaxMessageSize;
            if (st->Config.receiveQueueCapacity <= 0) st->Config.receiveQueueCapacity = NetworkParameterConstants.ReceiveQueueCapacity;
            if (st->Config.sendQueueCapacity <= 0) st->Config.sendQueueCapacity = NetworkParameterConstants.SendQueueCapacity;

            if (st->Settings.TryGet(out NetworkSimulatorParameter simParam))
            {
                st->DriverSimulator = simParam;
                st->HasDriverSimulator = 1;
                st->DriverSimRng = 0x51A7B3C9u;
            }
            st->RelayStatus = st->Settings.TryGet(out RelayNetworkParameter _)
                ? RelayConnectionStatus.NotEstablished
                : RelayConnectionStatus.NotUsingRelay;

            // Allocate and initialize unmanaged interface copy
            st->InterfacePtr = UnsafeUtility.Malloc(sizeof(N), UnsafeUtility.AlignOf<N>(), Allocator.Persistent);
            *(N*)st->InterfacePtr = networkInterface;
            st->InterfaceOpsId = NetworkInterfaceVTableRegistry.GetId<N>();
            var ops = NetworkInterfaceVTableRegistry.Get(st->InterfaceOpsId);

            // Configure driver-level secure protocol for non-WSS interfaces
            if (!ops.HandlesOwnTls && st->Settings.TryGet(out SecureNetworkProtocolParameter secParam))
            {
                st->UsesDriverCrypto = 1;
                st->SecureContextHandle = SecureSessionRegistry.Register(SecureSessionContext.Create(secParam));
            }

            int padding = 64;
            ops.Init(st->InterfacePtr, ref st->Settings, ref padding);
            if (padding < 64) padding = 64;
            st->PacketPadding = padding;

            int maxWirePacket = st->Config.maxMessageSize + 128 + (st->UsesDriverCrypto != 0 ? 4096 : 0);
            st->ReceiveQueue = PacketsQueue.Create(st->Config.receiveQueueCapacity, maxWirePacket, padding, Allocator.Persistent);
            st->SendQueue = PacketsQueue.Create(st->Config.sendQueueCapacity, maxWirePacket, padding, Allocator.Persistent);
            st->ReceiveResult = OperationResult.Create(Allocator.Persistent);

            st->Stages = (RegisteredStage*)UnsafeUtility.Malloc((long)MaxRegisteredStages * sizeof(RegisteredStage), UnsafeUtility.AlignOf<RegisteredStage>(), Allocator.Persistent);
            UnsafeUtility.MemClear(st->Stages, (long)MaxRegisteredStages * sizeof(RegisteredStage));

            st->Pipelines = (PipelineDefinition*)UnsafeUtility.Malloc((long)MaxPipelines * sizeof(PipelineDefinition), UnsafeUtility.AlignOf<PipelineDefinition>(), Allocator.Persistent);
            UnsafeUtility.MemClear(st->Pipelines, (long)MaxPipelines * sizeof(PipelineDefinition));

            st->ConnectionCapacity = 16;
            st->Connections = (ConnectionSlot*)UnsafeUtility.Malloc((long)st->ConnectionCapacity * sizeof(ConnectionSlot), UnsafeUtility.AlignOf<ConnectionSlot>(), Allocator.Persistent);
            UnsafeUtility.MemClear(st->Connections, (long)st->ConnectionCapacity * sizeof(ConnectionSlot));
            for (int i = 0; i < st->ConnectionCapacity; i++)
            {
                st->Connections[i].EventListHead = -1;
                st->Connections[i].EventListTail = -1;
            }

            st->SessionMapCapacity = 64;
            st->SessionMap = (SessionMapEntry*)UnsafeUtility.Malloc((long)st->SessionMapCapacity * sizeof(SessionMapEntry), UnsafeUtility.AlignOf<SessionMapEntry>(), Allocator.Persistent);
            UnsafeUtility.MemClear(st->SessionMap, (long)st->SessionMapCapacity * sizeof(SessionMapEntry));

            st->AcceptCapacity = 32;
            st->AcceptQueue = (int*)UnsafeUtility.Malloc((long)st->AcceptCapacity * sizeof(int), sizeof(int), Allocator.Persistent);

            st->EventCapacity = st->Config.receiveQueueCapacity > 256 ? st->Config.receiveQueueCapacity * 2 : 512;
            st->Events = (EventEntry*)UnsafeUtility.Malloc((long)st->EventCapacity * sizeof(EventEntry), UnsafeUtility.AlignOf<EventEntry>(), Allocator.Persistent);
            InitEventPool(st, 0, st->EventCapacity);
            st->EventGlobalHead = -1;
            st->EventGlobalTail = -1;
            st->EventFreeHead = 0;

            st->EventDataCapacity = 512 * 1024;
            st->EventDataSlab = (byte*)UnsafeUtility.Malloc(st->EventDataCapacity, 16, Allocator.Persistent);

            st->SendHandles = (SendHandle*)UnsafeUtility.Malloc((long)MaxInFlightSendHandles * sizeof(SendHandle), UnsafeUtility.AlignOf<SendHandle>(), Allocator.Persistent);
            UnsafeUtility.MemClear(st->SendHandles, (long)MaxInFlightSendHandles * sizeof(SendHandle));
            for (int i = 0; i < MaxInFlightSendHandles; i++)
            {
                st->SendHandles[i].Driver = st;
                st->SendHandles[i].Generation = 1;
            }

            st->TempScratchCapacity = maxWirePacket + 256;
            st->TempScratch = (byte*)UnsafeUtility.Malloc(st->TempScratchCapacity, 16, Allocator.Persistent);

            st->NextSessionId = (uint)(Stopwatch.GetTimestamp() & 0x7FFFFFFF) | 1u;
            st->NextNonce = (uint)((Stopwatch.GetTimestamp() >> 8) & 0x7FFFFFFF) | 1u;

            var driver = new NetworkDriver { m_State = st };

            // Auto-register all built-in pipeline stages
            driver.RegisterPipelineStage(default(NullPipelineStage));
            driver.RegisterPipelineStage(default(UnreliableSequencedPipelineStage));
            driver.RegisterPipelineStage(default(ReliableSequencedPipelineStage));
            driver.RegisterPipelineStage(default(FragmentationPipelineStage));
            driver.RegisterPipelineStage(default(SimulatorPipelineStage));
#pragma warning disable CS0618
            driver.RegisterPipelineStage(default(SimulatorPipelineStageInSend));
#pragma warning restore CS0618

            // Copy back initialized interface to ref parameter so callers inspecting ref N see initialized state
            networkInterface = *(N*)st->InterfacePtr;

            return driver;
        }

        private static void InitEventPool(DriverState* st, int startIdx, int endIdx)
        {
            for (int i = startIdx; i < endIdx; i++)
            {
                st->Events[i] = new EventEntry
                {
                    NextGlobal = (i + 1 < endIdx) ? (i + 1) : -1,
                    PrevGlobal = -1,
                    NextForConn = -1,
                    Active = 0
                };
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void Lock(DriverState* st)
        {
            while (Interlocked.CompareExchange(ref st->SpinLock, 1, 0) != 0)
                Thread.SpinWait(1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void Unlock(DriverState* st)
        {
            Volatile.Write(ref st->SpinLock, 0);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static long GetNowMs(DriverState* st)
        {
            if (st->Config.fixedFrameTimeMS > 0)
                return st->FixedClockMs;
            return (Stopwatch.GetTimestamp() * 1000L) / Stopwatch.Frequency;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static long PackSendToken(ushort driverId, int slotIdx, long generation)
        {
            long gen40 = generation & 0xFFFFFFFFFFL;
            return (gen40 << 24) | ((long)(slotIdx & 0xFF) << 16) | (long)driverId;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void UnpackSendToken(long token, out ushort driverId, out int slotIdx)
        {
            driverId = (ushort)(token & 0xFFFF);
            slotIdx = (int)((token >> 16) & 0xFF);
        }

        public void RegisterPipelineStage<T>(T stage) where T : unmanaged, INetworkPipelineStage
        {
            if (m_State == null)
                throw new InvalidOperationException("NetworkDriver is not created.");

            NetworkPipelineStageId id = NetworkPipelineStageId.Get<T>();
            int idx = FindRegisteredStageIndex(m_State, id);
            if (idx >= 0)
            {
                ref RegisteredStage existing = ref m_State->Stages[idx];
                if (existing.StaticBuffer != null)
                {
                    UnsafeUtility.Free(existing.StaticBuffer, Allocator.Persistent);
                    existing.StaticBuffer = null;
                }
                int sSize = stage.StaticSize;
                existing.StaticBuffer = sSize > 0 ? (byte*)UnsafeUtility.Malloc(sSize, 16, Allocator.Persistent) : null;
                if (existing.StaticBuffer != null) UnsafeUtility.MemClear(existing.StaticBuffer, sSize);
                existing.StaticBufferLength = sSize;
                existing.Stage = stage.StaticInitialize(existing.StaticBuffer, sSize, m_State->Settings.AsReadOnly());
                return;
            }

            if (m_State->StageCount >= MaxRegisteredStages)
                throw new InvalidOperationException("Maximum number of registered pipeline stages exceeded.");

            int newIdx = m_State->StageCount++;
            ref RegisteredStage slot = ref m_State->Stages[newIdx];
            slot.StageId = id;
            int staticSize = stage.StaticSize;
            slot.StaticBuffer = staticSize > 0 ? (byte*)UnsafeUtility.Malloc(staticSize, 16, Allocator.Persistent) : null;
            if (slot.StaticBuffer != null) UnsafeUtility.MemClear(slot.StaticBuffer, staticSize);
            slot.StaticBufferLength = staticSize;
            slot.Stage = stage.StaticInitialize(slot.StaticBuffer, staticSize, m_State->Settings.AsReadOnly());
        }

        internal void ApplySimulatorStageParameters(SimulatorUtility.Parameters newParams)
        {
            if (m_State == null) return;
            UpdateSimStageStatic(m_State, NetworkPipelineStageId.Get<SimulatorPipelineStage>(), newParams);
#pragma warning disable CS0618
            UpdateSimStageStatic(m_State, NetworkPipelineStageId.Get<SimulatorPipelineStageInSend>(), newParams);
#pragma warning restore CS0618
        }

        private static void UpdateSimStageStatic(DriverState* st, NetworkPipelineStageId stageId, SimulatorUtility.Parameters newParams)
        {
            int idx = FindRegisteredStageIndex(st, stageId);
            if (idx < 0) return;
            ref RegisteredStage rs = ref st->Stages[idx];
            if (rs.StaticBuffer != null && rs.StaticBufferLength >= sizeof(SimulatorStageCore.StaticState))
            {
                SimulatorStageCore.StaticState* ss = (SimulatorStageCore.StaticState*)rs.StaticBuffer;
                ss->Params = newParams;
            }
        }

        internal void ApplyDriverSimulatorParameters(NetworkSimulatorParameter newParams)
        {
            if (m_State == null) return;
            m_State->DriverSimulator = newParams;
            m_State->HasDriverSimulator = 1;
            if (m_State->DriverSimRng == 0) m_State->DriverSimRng = 0x51A7B3C9u;
        }

        internal RelayConnectionStatus GetRelayStatusInternal()
        {
            return m_State != null ? m_State->RelayStatus : RelayConnectionStatus.NotUsingRelay;
        }

        internal int PipelineCountInternal => m_State != null ? m_State->PipelineCount : 0;

        public NetworkPipeline CreatePipeline(params Type[] stages)
        {
            if (m_State == null)
                throw new InvalidOperationException("NetworkDriver is not created.");
            if (stages == null || stages.Length == 0)
                return NetworkPipeline.Null;

            var ids = new NativeArray<NetworkPipelineStageId>(stages.Length, Allocator.Temp);
            try
            {
                for (int i = 0; i < stages.Length; i++)
                {
                    if (stages[i] == null)
                        throw new ArgumentNullException(nameof(stages));
                    ids[i] = NetworkPipelineStageId.FromType(stages[i]);
                }
                return CreatePipeline(ids);
            }
            finally
            {
                ids.Dispose();
            }
        }

        public NetworkPipeline CreatePipeline(NativeArray<NetworkPipelineStageId> stages)
        {
            if (m_State == null)
                throw new InvalidOperationException("NetworkDriver is not created.");
            if (!stages.IsCreated || stages.Length == 0)
                return NetworkPipeline.Null;
            if (stages.Length > MaxStagesPerPipeline)
                throw new ArgumentException($"Pipeline cannot have more than {MaxStagesPerPipeline} stages.");
            if (m_State->PipelineCount >= MaxPipelines)
                throw new InvalidOperationException($"Maximum pipeline count ({MaxPipelines}) exceeded.");

            int pipeIndex = m_State->PipelineCount;
            ref PipelineDefinition def = ref m_State->Pipelines[pipeIndex];
            def.StageCount = stages.Length;
            int headerSum = SystemHeaderSize + (m_State->UsesDriverCrypto != 0 ? SecureSessionContext.OverheadBytes + 5 : 0);
            int payloadCap = 0;

            for (int i = 0; i < stages.Length; i++)
            {
                int regIdx = FindRegisteredStageIndex(m_State, stages[i]);
                if (regIdx < 0)
                    throw new ArgumentException($"Pipeline stage ID {stages[i].m_Id} is not registered on this NetworkDriver.");
                def.StageRegIndices[i] = regIdx;
                ref NetworkPipelineStage stg = ref m_State->Stages[regIdx].Stage;
                headerSum += stg.HeaderCapacity;
                if (stg.PayloadCapacity > payloadCap)
                    payloadCap = stg.PayloadCapacity;
            }

            def.TotalHeaderCapacity = headerSum;
            def.PayloadCapacity = payloadCap;
            m_State->PipelineCount = pipeIndex + 1;

            for (int c = 0; c < m_State->ConnectionCapacity; c++)
            {
                if (m_State->Connections[c].State != NetworkConnection.State.Disconnected)
                    EnsureConnectionPipelineBuffers(m_State, m_State->Connections + c);
            }

            return new NetworkPipeline(pipeIndex + 1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int FindRegisteredStageIndex(DriverState* st, NetworkPipelineStageId id)
        {
            for (int i = 0; i < st->StageCount; i++)
            {
                if (st->Stages[i].StageId.m_Id == id.m_Id)
                    return i;
            }
            return -1;
        }

        public int Bind(NetworkEndpoint endpoint)
        {
            if (m_State == null)
                return (int)StatusCode.NetworkStateMismatch;
            var ops = NetworkInterfaceVTableRegistry.Get(m_State->InterfaceOpsId);
            int res = ops.Bind(m_State->InterfacePtr, endpoint);
            m_State->Bound = res == 0 ? (byte)1 : (byte)0;
            if (res != 0) m_State->Listening = 0;
            return res;
        }

        public int Listen()
        {
            if (m_State == null || m_State->Bound == 0)
                return (int)StatusCode.NetworkStateMismatch;
            var ops = NetworkInterfaceVTableRegistry.Get(m_State->InterfaceOpsId);
            int res = ops.Listen(m_State->InterfacePtr);
            if (res == 0)
                m_State->Listening = 1;
            return res;
        }

        public void SetAcceptPayload(NativeArray<byte> payload)
        {
            if (m_State == null) return;
            if (m_State->AcceptPayload != null)
            {
                UnsafeUtility.Free(m_State->AcceptPayload, Allocator.Persistent);
                m_State->AcceptPayload = null;
                m_State->AcceptPayloadLen = 0;
            }
            if (payload.IsCreated && payload.Length > 0)
            {
                m_State->AcceptPayload = (byte*)UnsafeUtility.Malloc(payload.Length, 8, Allocator.Persistent);
                UnsafeUtility.MemCpy(m_State->AcceptPayload, payload.GetUnsafeReadOnlyPtr(), payload.Length);
                m_State->AcceptPayloadLen = payload.Length;
            }
        }

        public NetworkEndpoint GetLocalEndpoint()
        {
            if (m_State == null) return default;
            var ops = NetworkInterfaceVTableRegistry.Get(m_State->InterfaceOpsId);
            return ops.GetLocalEndpoint(m_State->InterfacePtr);
        }

        [Obsolete("LocalEndPoint has been renamed to GetLocalEndpoint. (UnityUpgradable) -> GetLocalEndpoint()", false)]
        public NetworkEndpoint LocalEndPoint() => GetLocalEndpoint();

        public NetworkEndpoint GetRemoteEndpoint(NetworkConnection connection)
        {
            if (m_State == null || !TryGetConnectionSlot(m_State, connection, out ConnectionSlot* slot))
                return default;
            return slot->RemoteEndpoint;
        }

        [Obsolete("RemoteEndPoint has been renamed to GetRemoteEndpoint. (UnityUpgradable) -> GetRemoteEndpoint(*)", false)]
        public NetworkEndpoint RemoteEndPoint(NetworkConnection id) => GetRemoteEndpoint(id);

        public NetworkConnection Connect(NetworkEndpoint endpoint)
        {
            return Connect(endpoint, default);
        }

        public NetworkConnection Connect(NetworkEndpoint endpoint, NativeArray<byte> payload)
        {
            if (m_State == null || !endpoint.IsValid)
                return default;

            if (m_State->Bound == 0)
            {
                NetworkEndpoint autoBind = endpoint.Family == NetworkFamily.Ipv6
                    ? NetworkEndpoint.AnyIpv6
                    : NetworkEndpoint.AnyIpv4;
                if (Bind(autoBind) != 0)
                    return default;
            }

            int slotIdx = AllocateConnectionSlot(m_State);
            ConnectionSlot* slot = m_State->Connections + slotIdx;
            long now = GetNowMs(m_State);

            slot->State = NetworkConnection.State.Connecting;
            slot->Version = slot->Version == 0 ? 1 : slot->Version + 1;
            slot->SessionId = 0;
            slot->ClientNonce = ++m_State->NextNonce;
            if (slot->ClientNonce == 0) slot->ClientNonce = ++m_State->NextNonce;
            slot->RemoteEndpoint = endpoint;
            slot->LastSendMs = now;
            slot->LastRecvMs = now;
            slot->LastConnectAttemptMs = now;
            slot->ConnectAttempts = 1;
            slot->PendingDisconnect = 0;
            slot->DisconnectReasonByte = 0;
            slot->IsClientSide = 1;
            slot->IsSecureEstablished = 0;
            slot->QueuedEventCount = 0;
            slot->EventListHead = -1;
            slot->EventListTail = -1;

            SetConnectionPayload(slot, payload.IsCreated ? (byte*)payload.GetUnsafeReadOnlyPtr() : null, payload.IsCreated ? payload.Length : 0);
            EnsureConnectionPipelineBuffers(m_State, slot);

            if (m_State->UsesDriverCrypto != 0)
            {
                if (!SendSecureConnectionRequestPacket(m_State, slot))
                {
                    // Invalid client secure configuration: emit AuthenticationFailure
                    slot->State = NetworkConnection.State.Disconnected;
                    byte reason = (byte)DisconnectReason.AuthenticationFailure;
                    EnqueueEventLocked(m_State, slot, NetworkEvent.Type.Disconnect, new NetworkConnection(slotIdx, slot->Version), NetworkPipeline.Null, &reason, 1);
                }
            }
            else
            {
                SendConnectionRequestPacket(m_State, slot);
            }

            return new NetworkConnection(slotIdx, slot->Version);
        }

        public NetworkConnection Accept()
        {
            return Accept(out _);
        }

        public NetworkConnection Accept(out NativeArray<byte> payload)
        {
            payload = default;
            if (m_State == null || m_State->AcceptCount == 0)
                return default;

            int slotIdx = m_State->AcceptQueue[m_State->AcceptHead];
            m_State->AcceptHead = (m_State->AcceptHead + 1) % m_State->AcceptCapacity;
            m_State->AcceptCount--;

            if ((uint)slotIdx >= (uint)m_State->ConnectionCapacity)
                return default;

            ConnectionSlot* slot = m_State->Connections + slotIdx;
            if (slot->ConnectPayload != null && slot->ConnectPayloadLen > 0)
            {
                payload = CollectionHelper.ConvertExistingDataToNativeArray<byte>(
                    slot->ConnectPayload, slot->ConnectPayloadLen, AllocatorManager.None);
            }
            else
            {
                payload = CollectionHelper.ConvertExistingDataToNativeArray<byte>(
                    m_State->TempScratch, 0, AllocatorManager.None);
            }

            return new NetworkConnection(slotIdx, slot->Version);
        }

        public int Disconnect(NetworkConnection connection)
        {
            if (m_State == null)
                return (int)StatusCode.NetworkStateMismatch;
            if (!connection.IsCreated)
                return (int)StatusCode.NetworkIdMismatch;
            if ((uint)connection.m_InternalId >= (uint)m_State->ConnectionCapacity)
                return (int)StatusCode.NetworkIdMismatch;

            ConnectionSlot* slot = m_State->Connections + connection.m_InternalId;
            if (slot->Version != connection.m_Version)
                return (int)StatusCode.NetworkVersionMismatch;
            if (slot->State == NetworkConnection.State.Disconnected)
                return (int)StatusCode.NetworkStateMismatch;

            slot->State = NetworkConnection.State.Disconnecting;
            slot->PendingDisconnect = 1;
            slot->DisconnectReasonByte = (byte)DisconnectReason.ClosedByRemote;
            return (int)StatusCode.Success;
        }

        internal int CloseConnectionInternal(NetworkConnection connection)
        {
            if (m_State == null || !TryGetConnectionSlot(m_State, connection, out ConnectionSlot* slot))
                return (int)StatusCode.NetworkIdMismatch;
            RemoveSessionMapEntry(m_State, slot->SessionId, connection.m_InternalId);
            if (m_State->UsesDriverCrypto != 0)
            {
                if (slot->SessionId != 0)
                    SecureSessionRegistry.Get(m_State->SecureContextHandle)?.RemovePeer(slot->SessionId);
                if (slot->ClientNonce != 0)
                    SecureSessionRegistry.Get(m_State->SecureContextHandle)?.RemovePendingHandshake(slot->ClientNonce);
            }
            slot->State = NetworkConnection.State.Disconnected;
            slot->PendingDisconnect = 0;
            return (int)StatusCode.Success;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public NetworkConnection.State GetConnectionState(NetworkConnection connection)
        {
            if (m_State == null || !connection.IsCreated)
                return NetworkConnection.State.Disconnected;
            if ((uint)connection.m_InternalId >= (uint)m_State->ConnectionCapacity)
                return NetworkConnection.State.Disconnected;
            ConnectionSlot* slot = m_State->Connections + connection.m_InternalId;
            if (slot->Version != connection.m_Version)
                return NetworkConnection.State.Disconnected;
            return slot->State;
        }

        public int GetEventQueueSizeForConnection(NetworkConnection connection)
        {
            if (m_State == null || !TryGetConnectionSlot(m_State, connection, out ConnectionSlot* slot))
                return 0;
            return slot->QueuedEventCount;
        }

        public int MaxHeaderSize(NetworkPipeline pipe)
        {
            int cryptoOverhead = (m_State != null && m_State->UsesDriverCrypto != 0) ? (SecureSessionContext.OverheadBytes + 5) : 0;
            if (m_State == null || pipe.m_Id <= 0 || pipe.m_Id > m_State->PipelineCount)
                return SystemHeaderSize + cryptoOverhead;
            return m_State->Pipelines[pipe.m_Id - 1].TotalHeaderCapacity;
        }

        public int GetMaxSupportedMessageSize(NetworkConnection connection)
        {
            if (m_State == null)
                return NetworkParameterConstants.MaxMessageSize;
            return m_State->Config.maxMessageSize;
        }

        public int GetMaxSupportedPayloadSize(NetworkConnection connection, NetworkPipeline pipe)
        {
            if (m_State == null)
                return 0;
            int maxMsg = GetMaxSupportedMessageSize(connection);
            if (pipe.m_Id > 0 && pipe.m_Id <= m_State->PipelineCount)
            {
                ref PipelineDefinition def = ref m_State->Pipelines[pipe.m_Id - 1];
                if (def.PayloadCapacity > 0)
                    return def.PayloadCapacity;
                int avail = maxMsg - def.TotalHeaderCapacity;
                return avail > 0 ? avail : 0;
            }
            int raw = maxMsg - MaxHeaderSize(NetworkPipeline.Null);
            return raw > 0 ? raw : 0;
        }

        public void GetPipelineBuffers(
            NetworkPipeline pipeline,
            NetworkPipelineStageId stageId,
            NetworkConnection connection,
            out NativeArray<byte> readProcessingBuffer,
            out NativeArray<byte> writeProcessingBuffer,
            out NativeArray<byte> sharedBuffer)
        {
            readProcessingBuffer = default;
            writeProcessingBuffer = default;
            sharedBuffer = default;

            if (m_State == null || pipeline.m_Id <= 0 || pipeline.m_Id > m_State->PipelineCount)
                return;
            if (!TryGetConnectionSlot(m_State, connection, out ConnectionSlot* slot))
                return;
            if (slot->PipelineBuffers == null || pipeline.m_Id > slot->AllocatedPipelines)
                return;

            ref PipelineDefinition def = ref m_State->Pipelines[pipeline.m_Id - 1];
            int regTarget = FindRegisteredStageIndex(m_State, stageId);
            if (regTarget < 0) return;

            for (int s = 0; s < def.StageCount; s++)
            {
                if (def.StageRegIndices[s] == regTarget)
                {
                    ConnStageBuffers* bufs = slot->PipelineBuffers + (pipeline.m_Id - 1) * MaxStagesPerPipeline + s;
                    if (bufs->RecvBuf != null && bufs->RecvLen > 0)
                        readProcessingBuffer = CollectionHelper.ConvertExistingDataToNativeArray<byte>(bufs->RecvBuf, bufs->RecvLen, AllocatorManager.None);
                    if (bufs->SendBuf != null && bufs->SendLen > 0)
                        writeProcessingBuffer = CollectionHelper.ConvertExistingDataToNativeArray<byte>(bufs->SendBuf, bufs->SendLen, AllocatorManager.None);
                    if (bufs->SharedBuf != null && bufs->SharedLen > 0)
                        sharedBuffer = CollectionHelper.ConvertExistingDataToNativeArray<byte>(bufs->SharedBuf, bufs->SharedLen, AllocatorManager.None);
                    return;
                }
            }
        }

        public DriverStatistics GetStatistics()
        {
            if (m_State == null) return default;
            DriverStatistics stats = m_State->Stats;
            if (m_State->RxQueueSamples > 0)
                stats.RxMeanQueueUsage = (float)((double)m_State->RxQueueSum / m_State->RxQueueSamples);
            if (m_State->TxQueueSamples > 0)
                stats.TxMeanQueueUsage = (float)((double)m_State->TxQueueSum / m_State->TxQueueSamples);
            return stats;
        }

        public ConnectionStatistics GetConnectionStatistics(NetworkConnection connection)
        {
            ConnectionStatistics cs = default;
            if (m_State == null || !TryGetConnectionSlot(m_State, connection, out ConnectionSlot* slot))
                return cs;

            if (slot->LatencySamples > 0)
            {
                cs.Latency.Current = slot->LatencyCurrent;
                cs.Latency.SmoothedCurrent = slot->LatencySmoothed;
                cs.Latency.Minimum = slot->LatencyMin;
                cs.Latency.Maximum = slot->LatencyMax;
                double mean = slot->LatencySum / slot->LatencySamples;
                cs.Latency.Mean = (float)mean;
                if (slot->LatencySamples > 1)
                {
                    double var = (slot->LatencySumSq / slot->LatencySamples) - (mean * mean);
                    cs.Latency.StandardDeviation = var > 0.0 ? (float)Math.Sqrt(var) : 0f;
                }
            }

            NetworkPipelineStageId relId = NetworkPipelineStageId.Get<ReliableSequencedPipelineStage>();
            int relRegIdx = FindRegisteredStageIndex(m_State, relId);
            if (relRegIdx >= 0 && slot->PipelineBuffers != null)
            {
                int maxP = slot->AllocatedPipelines < m_State->PipelineCount ? slot->AllocatedPipelines : m_State->PipelineCount;
                for (int p = 0; p < maxP; p++)
                {
                    ref PipelineDefinition def = ref m_State->Pipelines[p];
                    for (int s = 0; s < def.StageCount; s++)
                    {
                        if (def.StageRegIndices[s] == relRegIdx)
                        {
                            ConnStageBuffers* bufs = slot->PipelineBuffers + p * MaxStagesPerPipeline + s;
                            if (bufs->SharedBuf != null && bufs->SharedLen >= sizeof(ReliableUtility.SharedContext))
                            {
                                ReliableUtility.SharedContext* rctx = (ReliableUtility.SharedContext*)bufs->SharedBuf;
                                cs.Reliable = cs.Reliable + rctx->stats;
                            }
                        }
                    }
                }
            }

            return cs;
        }

        public int BeginSend(NetworkConnection connection, out DataStreamWriter writer, int requiredPayloadSize = 0)
        {
            return BeginSend(NetworkPipeline.Null, connection, out writer, requiredPayloadSize);
        }

        public int BeginSend(NetworkPipeline pipe, NetworkConnection connection, out DataStreamWriter writer, int requiredPayloadSize = 0)
        {
            writer = default;
            if (m_State == null)
                return (int)StatusCode.NetworkStateMismatch;
            if (!connection.IsCreated || (uint)connection.m_InternalId >= (uint)m_State->ConnectionCapacity)
                return (int)StatusCode.NetworkIdMismatch;

            ConnectionSlot* slot = m_State->Connections + connection.m_InternalId;
            if (slot->Version != connection.m_Version)
                return (int)StatusCode.NetworkVersionMismatch;
            if (slot->State != NetworkConnection.State.Connected)
                return (int)StatusCode.NetworkStateMismatch;

            if (pipe.m_Id < 0 || pipe.m_Id > m_State->PipelineCount)
                return (int)StatusCode.NetworkArgumentMismatch;

            int maxPayload = GetMaxSupportedPayloadSize(connection, pipe);
            if (requiredPayloadSize < 0)
                return (int)StatusCode.NetworkArgumentMismatch;
            if (requiredPayloadSize > maxPayload)
                return (int)StatusCode.NetworkPacketOverflow;

            int headerHeadroom = MaxHeaderSize(pipe) + 64;
            int capacity = requiredPayloadSize > maxPayload ? requiredPayloadSize : maxPayload;

            // Atomically claim a free SendHandle from pool (State: 0 -> 1)
            SendHandle* handle = null;
            int handleIdx = -1;
            for (int i = 0; i < MaxInFlightSendHandles; i++)
            {
                SendHandle* cand = m_State->SendHandles + i;
                if (Interlocked.CompareExchange(ref cand->State, 1, 0) == 0)
                {
                    handle = cand;
                    handleIdx = i;
                    break;
                }
            }
            if (handle == null)
                return (int)StatusCode.NetworkSendQueueFull;

            int neededTotal = headerHeadroom + capacity + 16;
            if (handle->Buffer == null || handle->BufferCapacity < neededTotal)
            {
                if (handle->Buffer != null)
                    UnsafeUtility.Free(handle->Buffer, Allocator.Persistent);
                handle->Buffer = (byte*)UnsafeUtility.Malloc(neededTotal, 16, Allocator.Persistent);
                handle->BufferCapacity = neededTotal;
            }

            handle->Connection = connection;
            handle->Pipeline = pipe;
            handle->HeaderHeadroom = headerHeadroom;
            handle->PayloadCapacity = capacity;
            long gen = ++handle->Generation;
            long token = PackSendToken(m_State->RegistryId, handleIdx, gen);
            Volatile.Write(ref handle->ActiveToken, token);

            writer = new DataStreamWriter(handle->Buffer + headerHeadroom, capacity);
            writer.m_SendHandleData = (IntPtr)token;
            return (int)StatusCode.Success;
        }

        public int EndSend(DataStreamWriter writer)
        {
            if (m_State == null)
                return (int)StatusCode.NetworkStateMismatch;
            return EndSendStatic(m_State, writer);
        }

        public void AbortSend(DataStreamWriter writer)
        {
            if (m_State == null) return;
            AbortSendStatic(m_State, writer);
        }

        private static bool TryClaimSendHandle(DriverState* expectedDriver, IntPtr rawToken, out DriverState* st, out SendHandle* handle)
        {
            st = null;
            handle = null;
            long token = rawToken.ToInt64();
            if (token == 0)
                return false;

            UnpackSendToken(token, out ushort driverId, out int slotIdx);
            if ((uint)slotIdx >= MaxInFlightSendHandles)
                return false;

            DriverState* resolved = DriverStateRegistry.Resolve(driverId);
            if (resolved == null || (expectedDriver != null && resolved != expectedDriver))
                return false;

            SendHandle* cand = resolved->SendHandles + slotIdx;

            // Single atomic CAS on the unique generation-packed ActiveToken:
            // stale/duplicate writers fail immediately without disturbing any reused slot!
            if (Interlocked.CompareExchange(ref cand->ActiveToken, 0, token) != token)
                return false;

            st = resolved;
            handle = cand;
            return true;
        }

        internal static void AbortSendStatic(DriverState* expectedDriver, DataStreamWriter writer)
        {
            if (!TryClaimSendHandle(expectedDriver, writer.m_SendHandleData, out _, out SendHandle* handle))
                return;
            Volatile.Write(ref handle->State, 0);
        }

        internal static int EndSendStatic(DriverState* expectedDriver, DataStreamWriter writer)
        {
            if (!TryClaimSendHandle(expectedDriver, writer.m_SendHandleData, out DriverState* st, out SendHandle* handle))
                return (int)StatusCode.NetworkSendHandleInvalid;

            writer.Flush();
            int writtenBytes = writer.Length;
            bool failedWrites = writer.HasFailedWrites;

            NetworkConnection conn = handle->Connection;
            NetworkPipeline pipe = handle->Pipeline;
            byte* payloadPtr = handle->Buffer + handle->HeaderHeadroom;

            int result;
            Lock(st);
            try
            {
                if (failedWrites)
                {
                    result = (int)StatusCode.NetworkPacketOverflow;
                }
                else if (!TryGetConnectionSlot(st, conn, out ConnectionSlot* slot) || slot->State != NetworkConnection.State.Connected)
                {
                    result = (int)StatusCode.NetworkStateMismatch;
                }
                else if (pipe.m_Id == 0)
                {
                    result = EnqueueDataDatagramLocked(st, slot, 0, payloadPtr, writtenBytes)
                        ? writtenBytes
                        : (int)StatusCode.NetworkSendQueueFull;
                }
                else
                {
                    result = ExecuteSendPipelineLocked(st, slot, pipe.m_Id, payloadPtr, writtenBytes);
                }
            }
            finally
            {
                Unlock(st);
                Volatile.Write(ref handle->State, 0);
            }

            return result;
        }

        private static int ExecuteSendPipelineLocked(DriverState* st, ConnectionSlot* slot, int pipeId, byte* payloadPtr, int writtenBytes)
        {
            ref PipelineDefinition def = ref st->Pipelines[pipeId - 1];
            int sendQueueBefore = st->SendQueue.Count;

            int relRegIdx = FindRegisteredStageIndex(st, NetworkPipelineStageId.Get<ReliableSequencedPipelineStage>());
            int fragRegIdx = FindRegisteredStageIndex(st, NetworkPipelineStageId.Get<FragmentationPipelineStage>());

            byte* relSharedSnapPtr = null;
            ushort savedNextSeq = 0;
            int savedUnacked = 0;
            int savedPktsSent = 0;
            byte* fragSendPtr = null;

            for (int s = 0; s < def.StageCount; s++)
            {
                ConnStageBuffers* bufs = slot->PipelineBuffers + (pipeId - 1) * MaxStagesPerPipeline + s;
                if (def.StageRegIndices[s] == relRegIdx && bufs->SharedBuf != null)
                {
                    relSharedSnapPtr = bufs->SharedBuf;
                    ReliableSequencedPipelineStage.SnapshotForRollback(relSharedSnapPtr, out savedNextSeq, out savedUnacked, out savedPktsSent);
                }
                if (def.StageRegIndices[s] == fragRegIdx && bufs->SendBuf != null)
                {
                    fragSendPtr = bufs->SendBuf;
                }
            }

            var inbound = new InboundSendBuffer
            {
                buffer = payloadPtr,
                bufferLength = writtenBytes,
                bufferWithHeaders = payloadPtr,
                bufferWithHeadersLength = writtenBytes,
                headerPadding = 0
            };

            long now = GetNowMs(st);
            int stageRes = RunSendStageRecursive(st, slot, pipeId, 0, ref inbound, NetworkPipelineStage.Requests.None, now);
            if (stageRes < 0)
            {
                st->SendQueue.TruncateTo(sendQueueBefore);
                if (relSharedSnapPtr != null)
                    ReliableSequencedPipelineStage.RollbackSend(relSharedSnapPtr, savedNextSeq, savedUnacked, savedPktsSent);
                if (fragSendPtr != null)
                    FragmentationPipelineStage.ResetSending(fragSendPtr);
                return stageRes;
            }

            return writtenBytes;
        }

        private static int RunSendStageRecursive(
            DriverState* st,
            ConnectionSlot* slot,
            int pipeId,
            int stageIdx,
            ref InboundSendBuffer inbound,
            NetworkPipelineStage.Requests initialRequests,
            long now)
        {
            ref PipelineDefinition def = ref st->Pipelines[pipeId - 1];
            if (stageIdx >= def.StageCount)
            {
                if (inbound.bufferWithHeadersLength <= 0)
                    return 0;
                return EnqueueDataDatagramLocked(st, slot, (byte)pipeId, inbound.bufferWithHeaders, inbound.bufferWithHeadersLength)
                    ? inbound.bufferLength
                    : (int)StatusCode.NetworkSendQueueFull;
            }

            int regIdx = def.StageRegIndices[stageIdx];
            ref RegisteredStage rs = ref st->Stages[regIdx];
            ConnStageBuffers* bufs = slot->PipelineBuffers + (pipeId - 1) * MaxStagesPerPipeline + stageIdx;

            int cryptoOverhead = st->UsesDriverCrypto != 0 ? (SecureSessionContext.OverheadBytes + 5) : 0;
            int downstreamHeaders = cryptoOverhead;
            for (int k = stageIdx + 1; k < def.StageCount; k++)
                downstreamHeaders += st->Stages[def.StageRegIndices[k]].Stage.HeaderCapacity;

            NetworkPipelineStage.Requests req = initialRequests;
            int guard = 0;
            int lastRes = 0;

            while (guard < MaxStageResumeIterations)
            {
                guard++;
                InboundSendBuffer cur = inbound;
                int hdrCap = rs.Stage.HeaderCapacity;
                var ctx = new NetworkPipelineContext
                {
                    internalProcessBuffer = bufs->SendBuf,
                    internalProcessBufferLength = bufs->SendLen,
                    internalSharedProcessBuffer = bufs->SharedBuf,
                    internalSharedProcessBufferLength = bufs->SharedLen,
                    staticInstanceBuffer = rs.StaticBuffer,
                    staticInstanceBufferLength = rs.StaticBufferLength,
                    header = hdrCap > 0 && cur.bufferWithHeaders != null
                        ? new DataStreamWriter(cur.bufferWithHeaders - hdrCap, hdrCap)
                        : default,
                    timestamp = now,
                    accumulatedHeaderCapacity = downstreamHeaders,
                    maxMessageSize = st->Config.maxMessageSize
                };

                int res = rs.Stage.Send.Ptr.Invoke(ref ctx, ref cur, ref req, SystemHeaderSize);
                if (res < 0)
                    return res;
                if ((req & NetworkPipelineStage.Requests.Error) != 0)
                    return (int)StatusCode.NetworkHeaderInvalid;
                lastRes = res;

                if (cur.bufferWithHeadersLength > 0)
                {
                    int downRes = RunSendStageRecursive(st, slot, pipeId, stageIdx + 1, ref cur, NetworkPipelineStage.Requests.None, now);
                    if (downRes < 0)
                        return downRes;
                }

                if ((req & NetworkPipelineStage.Requests.Resume) == 0)
                    return lastRes;
            }

            // Exceeded resume limit without completing -> explicit overflow error instead of silent truncation
            return (int)StatusCode.NetworkPacketOverflow;
        }

        private static void RunRecvStageRecursive(
            DriverState* st,
            ConnectionSlot* slot,
            int slotIdx,
            int pipeId,
            int stageIdx,
            ref InboundRecvBuffer inbound,
            NetworkPipelineStage.Requests initialRequests,
            long now)
        {
            if (stageIdx < 0)
            {
                if (inbound.bufferLength > 0)
                {
                    EnqueueEventLocked(
                        st,
                        slot,
                        NetworkEvent.Type.Data,
                        new NetworkConnection(slotIdx, slot->Version),
                        new NetworkPipeline(pipeId),
                        inbound.buffer,
                        inbound.bufferLength);
                }
                return;
            }

            ref PipelineDefinition def = ref st->Pipelines[pipeId - 1];
            int regIdx = def.StageRegIndices[stageIdx];
            ref RegisteredStage rs = ref st->Stages[regIdx];
            ConnStageBuffers* bufs = slot->PipelineBuffers + (pipeId - 1) * MaxStagesPerPipeline + stageIdx;

            NetworkPipelineStage.Requests req = initialRequests;
            int guard = 0;

            while (guard++ < MaxStageResumeIterations)
            {
                InboundRecvBuffer cur = inbound;
                var ctx = new NetworkPipelineContext
                {
                    internalProcessBuffer = bufs->RecvBuf,
                    internalProcessBufferLength = bufs->RecvLen,
                    internalSharedProcessBuffer = bufs->SharedBuf,
                    internalSharedProcessBufferLength = bufs->SharedLen,
                    staticInstanceBuffer = rs.StaticBuffer,
                    staticInstanceBufferLength = rs.StaticBufferLength,
                    header = default,
                    timestamp = now,
                    accumulatedHeaderCapacity = 0,
                    maxMessageSize = st->Config.maxMessageSize
                };

                rs.Stage.Receive.Ptr.Invoke(ref ctx, ref cur, ref req, SystemHeaderSize);

                if (cur.bufferLength > 0)
                {
                    RunRecvStageRecursive(st, slot, slotIdx, pipeId, stageIdx - 1, ref cur, NetworkPipelineStage.Requests.None, now);
                }

                if ((req & NetworkPipelineStage.Requests.Resume) == 0)
                    break;
            }
        }

        public JobHandle ScheduleFlushSend(JobHandle dependency = default)
        {
            dependency.Complete();
            if (m_State == null)
                return default;

            FlushSendQueueInternal(m_State, GetNowMs(m_State), includeDelayedReleases: false);
            return default;
        }

        public JobHandle ScheduleUpdate(JobHandle dependency = default)
        {
            dependency.Complete();
            if (m_State == null)
                return default;

            DriverState* st = m_State;
            if (st->Config.fixedFrameTimeMS > 0)
                st->FixedClockMs += st->Config.fixedFrameTimeMS;
            long now = GetNowMs(st);

            // Reclaim or compact EventDataSlab cleanly at tick boundary (prior DataStreamReaders expire on ScheduleUpdate)
            if (st->EventActiveCount == 0)
            {
                st->EventDataWritePos = 0;
            }
            else if (st->EventDataWritePos > (st->EventDataCapacity >> 1))
            {
                CompactEventDataSlabLocked(st);
            }

            // 1. Receive packets from underlying network interface
            st->ReceiveQueue.Clear();
            var recvArgs = new ReceiveJobArguments
            {
                ReceiveQueue = st->ReceiveQueue,
                ReceiveResult = st->ReceiveResult,
                Time = now
            };
            var ops = NetworkInterfaceVTableRegistry.Get(st->InterfaceOpsId);
            JobHandle rh = ops.ScheduleReceive(st->InterfacePtr, ref recvArgs, default);
            rh.Complete();
            st->ReceiveErrorCode = st->ReceiveResult.ErrorCode;

            int recvCount = st->ReceiveQueue.Count;
            if ((uint)recvCount > st->Stats.RxMaximumQueueUsage)
                st->Stats.RxMaximumQueueUsage = (uint)recvCount;
            st->RxQueueSamples++;
            st->RxQueueSum += (ulong)recvCount;

            ulong rxBytesThisTick = 0;

            // 2. Process all received datagrams
            for (int i = 0; i < recvCount; i++)
            {
                PacketProcessor proc = st->ReceiveQueue[i];
                if (proc.IsDropped || proc.Length <= 0)
                    continue;

                int pktLen = proc.Length;
                st->Stats.RxTotalPackets++;
                st->Stats.RxTotalBytes += (ulong)pktLen;
                st->Stats.RxPacketSizes.Record((uint)pktLen);
                rxBytesThisTick += (ulong)pktLen;

                // Apply driver-level receive simulator (packet loss / MTU)
                if (st->HasDriverSimulator != 0)
                {
                    if (st->DriverSimulator.ReceiveMtu > 0f && pktLen > st->DriverSimulator.ReceiveMtu)
                        continue;
                    if (st->DriverSimulator.ReceivePacketLossPercent > 0f && NextDriverSimPercent(st) < st->DriverSimulator.ReceivePacketLossPercent)
                        continue;
                }

                ProcessIncomingDatagram(st, (byte*)proc.GetUnsafePayloadPtr(), pktLen, ref proc.EndpointRef, now);
            }
            st->ReceiveQueue.Clear();
            if (rxBytesThisTick > 0)
                st->RxBwTracker.Record(rxBytesThisTick, now, ref st->Stats.RxBandwidth);

            // 3. Advance connection state machines & periodic pipeline stage updates
            for (int c = 0; c < st->ConnectionCapacity; c++)
            {
                ConnectionSlot* slot = st->Connections + c;
                if (slot->State == NetworkConnection.State.Disconnected)
                    continue;

                if (slot->PendingDisconnect != 0)
                {
                    if (SendDisconnectPacket(st, slot, (DisconnectReason)slot->DisconnectReasonByte))
                    {
                        RemoveSessionMapEntry(st, slot->SessionId, c);
                        if (st->UsesDriverCrypto != 0)
                        {
                            var secCtx = SecureSessionRegistry.Get(st->SecureContextHandle);
                            if (secCtx != null)
                            {
                                if (slot->SessionId != 0) secCtx.RemovePeer(slot->SessionId);
                                if (slot->ClientNonce != 0) secCtx.RemovePendingHandshake(slot->ClientNonce);
                            }
                        }
                        slot->PendingDisconnect = 0;
                        slot->State = NetworkConnection.State.Disconnected;
                    }
                    continue;
                }

                if (slot->State == NetworkConnection.State.Connecting)
                {
                    if (now - slot->LastConnectAttemptMs >= st->Config.connectTimeoutMS)
                    {
                        if (slot->ConnectAttempts >= st->Config.maxConnectAttempts)
                        {
                            if (st->UsesDriverCrypto != 0 && slot->ClientNonce != 0)
                                SecureSessionRegistry.Get(st->SecureContextHandle)?.RemovePendingHandshake(slot->ClientNonce);
                            slot->State = NetworkConnection.State.Disconnected;
                            byte reason = (byte)DisconnectReason.MaxConnectionAttempts;
                            EnqueueEventLocked(st, slot, NetworkEvent.Type.Disconnect, new NetworkConnection(c, slot->Version), NetworkPipeline.Null, &reason, 1);
                        }
                        else
                        {
                            slot->ConnectAttempts++;
                            slot->LastConnectAttemptMs = now;
                            if (st->UsesDriverCrypto != 0)
                                SendSecureConnectionRequestPacket(st, slot);
                            else
                                SendConnectionRequestPacket(st, slot);
                        }
                    }
                    continue;
                }

                if (slot->State == NetworkConnection.State.Connected)
                {
                    if (st->Config.disconnectTimeoutMS > 0 && now - slot->LastRecvMs >= st->Config.disconnectTimeoutMS)
                    {
                        RemoveSessionMapEntry(st, slot->SessionId, c);
                        if (st->UsesDriverCrypto != 0 && slot->SessionId != 0)
                            SecureSessionRegistry.Get(st->SecureContextHandle)?.RemovePeer(slot->SessionId);
                        slot->State = NetworkConnection.State.Disconnected;
                        byte reason = (byte)DisconnectReason.Timeout;
                        EnqueueEventLocked(st, slot, NetworkEvent.Type.Disconnect, new NetworkConnection(c, slot->Version), NetworkPipeline.Null, &reason, 1);
                        continue;
                    }

                    if (st->Config.heartbeatTimeoutMS > 0 && now - slot->LastSendMs >= st->Config.heartbeatTimeoutMS)
                    {
                        SendHeartbeatPacket(st, slot, PktHeartbeatPing, now);
                    }

                    int maxP = slot->AllocatedPipelines < st->PipelineCount ? slot->AllocatedPipelines : st->PipelineCount;
                    for (int p = 0; p < maxP; p++)
                    {
                        int pipeId = p + 1;
                        ref PipelineDefinition def = ref st->Pipelines[p];

                        for (int s = def.StageCount - 1; s >= 0; s--)
                        {
                            InboundRecvBuffer emptyRecv = default;
                            RunRecvStageRecursive(st, slot, c, pipeId, s, ref emptyRecv, NetworkPipelineStage.Requests.Update, now);
                        }

                        for (int s = 0; s < def.StageCount; s++)
                        {
                            InboundSendBuffer emptySend = default;
                            RunSendStageRecursive(st, slot, pipeId, s, ref emptySend, NetworkPipelineStage.Requests.Update, now);
                        }
                    }
                }
            }

            // 4. Flush outgoing datagrams through network interface (releasing delayed packets AFTER driver simulation)
            FlushSendQueueInternal(st, now, includeDelayedReleases: true);
            return default;
        }

        private static void EnsureDriverSimDelayBuffers(DriverState* st)
        {
            if (st->DriverSimDelayMeta != null) return;
            int cap = 128;
            int slotSize = st->Config.maxMessageSize + 128;
            st->DriverSimDelayCapacity = cap;
            st->DriverSimDelaySlotSize = slotSize;
            st->DriverSimDelayMeta = (DriverDelayedPacket*)UnsafeUtility.Malloc((long)cap * sizeof(DriverDelayedPacket), UnsafeUtility.AlignOf<DriverDelayedPacket>(), Allocator.Persistent);
            UnsafeUtility.MemClear(st->DriverSimDelayMeta, (long)cap * sizeof(DriverDelayedPacket));
            st->DriverSimDelayData = (byte*)UnsafeUtility.Malloc((long)cap * slotSize, 16, Allocator.Persistent);
        }

        private static bool TryEnqueueDriverSimDelay(DriverState* st, ref NetworkEndpoint ep, void* data, int len, long releaseMs)
        {
            EnsureDriverSimDelayBuffers(st);
            if (len > st->DriverSimDelaySlotSize) return false;
            for (int i = 0; i < st->DriverSimDelayCapacity; i++)
            {
                DriverDelayedPacket* m = st->DriverSimDelayMeta + i;
                if (m->Occupied == 0)
                {
                    m->Occupied = 1;
                    m->Endpoint = ep;
                    m->ReleaseTimeMs = releaseMs;
                    m->Length = len;
                    if (len > 0)
                        UnsafeUtility.MemCpy(st->DriverSimDelayData + (long)i * st->DriverSimDelaySlotSize, data, len);
                    return true;
                }
            }
            return false;
        }

        private static void FlushDriverSimulatorDelayed(DriverState* st, long now)
        {
            if (st->DriverSimDelayMeta == null) return;
            for (int i = 0; i < st->DriverSimDelayCapacity; i++)
            {
                DriverDelayedPacket* m = st->DriverSimDelayMeta + i;
                if (m->Occupied != 0 && m->ReleaseTimeMs <= now)
                {
                    if (st->SendQueue.EnqueuePacket(out PacketProcessor proc))
                    {
                        proc.EndpointRef = m->Endpoint;
                        if (m->Length > 0 && m->Length <= proc.BytesAvailableAtEnd)
                            proc.AppendToPayload(st->DriverSimDelayData + (long)i * st->DriverSimDelaySlotSize, m->Length);
                        m->Occupied = 0;
                    }
                }
            }
        }

        private static void FlushSendQueueInternal(DriverState* st, long now, bool includeDelayedReleases)
        {
            int originalCount = st->SendQueue.Count;
            ulong txBytesThisTick = 0;

            for (int i = 0; i < originalCount; i++)
            {
                var proc = st->SendQueue[i];
                if (proc.IsDropped || proc.Length <= 0) continue;

                if (st->HasDriverSimulator != 0)
                {
                    if (st->DriverSimulator.SendPacketLossPercent > 0f &&
                        NextDriverSimPercent(st) < st->DriverSimulator.SendPacketLossPercent)
                    {
                        proc.Drop();
                        continue;
                    }

                    bool dup = st->DriverSimulator.SendDuplicatePercent > 0f &&
                        NextDriverSimPercent(st) < st->DriverSimulator.SendDuplicatePercent;

                    int delay = (int)st->DriverSimulator.SendDelayMS;
                    if (st->DriverSimulator.SendJitterMS > 0)
                    {
                        int jitter = (int)st->DriverSimulator.SendJitterMS;
                        int offset = (int)(NextDriverSimPercent(st) * (jitter * 2) * 0.01f) - jitter;
                        delay += offset;
                        if (delay < 0) delay = 0;
                    }

                    if (delay > 0)
                    {
                        if (dup)
                            TryEnqueueDriverSimDelay(st, ref proc.EndpointRef, proc.GetUnsafePayloadPtr(), proc.Length, now + delay);
                        if (TryEnqueueDriverSimDelay(st, ref proc.EndpointRef, proc.GetUnsafePayloadPtr(), proc.Length, now + delay))
                        {
                            proc.Drop();
                            continue;
                        }
                    }
                    else if (dup && st->SendQueue.EnqueuePacket(out PacketProcessor dupProc))
                    {
                        dupProc.EndpointRef = proc.EndpointRef;
                        dupProc.AppendToPayload(proc.GetUnsafePayloadPtr(), proc.Length);
                    }
                }

                st->Stats.TxTotalPackets++;
                st->Stats.TxTotalBytes += (ulong)proc.Length;
                st->Stats.TxPacketSizes.Record((uint)proc.Length);
                txBytesThisTick += (ulong)proc.Length;
            }

            // Append previously-delayed packets AFTER the simulator loop so they are NEVER re-delayed/re-dropped!
            int beforeDelayedRelease = st->SendQueue.Count;
            if (includeDelayedReleases)
                FlushDriverSimulatorDelayed(st, now);

            // Account for duplicates and released delayed packets
            for (int i = originalCount; i < st->SendQueue.Count; i++)
            {
                var proc = st->SendQueue[i];
                if (proc.IsDropped || proc.Length <= 0) continue;
                st->Stats.TxTotalPackets++;
                st->Stats.TxTotalBytes += (ulong)proc.Length;
                st->Stats.TxPacketSizes.Record((uint)proc.Length);
                txBytesThisTick += (ulong)proc.Length;
            }

            int totalQueued = st->SendQueue.Count;
            if ((uint)totalQueued > st->Stats.TxMaximumQueueUsage)
                st->Stats.TxMaximumQueueUsage = (uint)totalQueued;
            st->TxQueueSamples++;
            st->TxQueueSum += (ulong)totalQueued;

            if (txBytesThisTick > 0)
                st->TxBwTracker.Record(txBytesThisTick, now, ref st->Stats.TxBandwidth);

            if (totalQueued == 0)
                return;

            var sendArgs = new SendJobArguments
            {
                SendQueue = st->SendQueue,
                Time = now
            };
            var ops = NetworkInterfaceVTableRegistry.Get(st->InterfaceOpsId);
            JobHandle sh = ops.ScheduleSend(st->InterfacePtr, ref sendArgs, default);
            sh.Complete();
            st->SendQueue.Clear();
        }

        private static void ProcessIncomingDatagram(DriverState* st, byte* data, int len, ref NetworkEndpoint sender, long now)
        {
            if (len < 1) return;
            byte header = data[0];
            if ((header & ProtocolMagicMask) != ProtocolMagic)
                return;
            byte pktType = (byte)(header & PacketTypeMask);

            // Enforce strict secure boundary: never accept plaintext frames when driver crypto is active!
            if (st->UsesDriverCrypto != 0)
            {
                if (pktType == PktSecureEncrypted)
                {
                    if (len < 5 + SecureSessionContext.OverheadBytes) return;
                    uint sessionId = *(uint*)(data + 1);
                    int idx = FindConnectedBySessionAndEndpoint(st, sessionId, ref sender);
                    if (idx < 0) return;
                    var secCtx = SecureSessionRegistry.Get(st->SecureContextHandle);
                    if (secCtx == null) return;
                    if (!secCtx.TryDecrypt(sessionId, data + 5, len - 5, st->TempScratch, st->TempScratchCapacity, out int plainLen))
                        return;
                    ProcessDecryptedInnerPacket(st, st->TempScratch, plainLen, ref sender, now);
                    return;
                }

                if (pktType == PktSecureConnectRequest)
                {
                    HandleSecureConnectRequest(st, data, len, ref sender, now);
                    return;
                }

                if (pktType == PktSecureConnectAccept)
                {
                    HandleSecureConnectAccept(st, data, len, ref sender, now);
                    return;
                }

                if (pktType == PktSecureConnectReject)
                {
                    HandleSecureConnectReject(st, data, len, ref sender);
                    return;
                }

                // Plaintext connection attempt against a secure server -> explicitly reject with AuthenticationFailure!
                if (pktType == PktConnectionRequest && st->Listening != 0 && len >= 5)
                {
                    uint clientNonce = *(uint*)(data + 1);
                    SendSecureRejectPacket(st, ref sender, clientNonce, DisconnectReason.AuthenticationFailure);
                }
                return;
            }

            // Plaintext driver receiving secure reject/request -> fail authentication explicitly
            if (pktType == PktSecureConnectRequest && st->Listening != 0 && len >= 5)
            {
                uint clientNonce = *(uint*)(data + 1);
                SendSecureRejectPacket(st, ref sender, clientNonce, DisconnectReason.AuthenticationFailure);
                return;
            }
            if (pktType == PktSecureConnectReject)
            {
                HandleSecureConnectReject(st, data, len, ref sender);
                return;
            }

            ProcessDecryptedInnerPacket(st, data, len, ref sender, now);
        }

        private static void ProcessDecryptedInnerPacket(DriverState* st, byte* data, int len, ref NetworkEndpoint sender, long now)
        {
            if (len < 1) return;
            byte header = data[0];
            if ((header & ProtocolMagicMask) != ProtocolMagic)
                return;
            byte pktType = (byte)(header & PacketTypeMask);

            switch (pktType)
            {
                case PktConnectionRequest:
                {
                    if (st->Listening == 0 || len < 7) return;
                    uint clientNonce = *(uint*)(data + 1);
                    ushort payloadLen = *(ushort*)(data + 5);
                    if (7 + payloadLen > len) return;

                    for (int i = 0; i < st->ConnectionCapacity; i++)
                    {
                        ConnectionSlot* ex = st->Connections + i;
                        if (ex->State == NetworkConnection.State.Connected &&
                            ex->ClientNonce == clientNonce &&
                            ex->RemoteEndpoint.Equals(sender))
                        {
                            ex->LastRecvMs = now;
                            SendConnectionAcceptPacket(st, ex);
                            return;
                        }
                    }

                    int slotIdx = AllocateConnectionSlot(st);
                    ConnectionSlot* slot = st->Connections + slotIdx;
                    slot->State = NetworkConnection.State.Connected;
                    slot->Version = slot->Version == 0 ? 1 : slot->Version + 1;
                    slot->SessionId = ++st->NextSessionId;
                    if (slot->SessionId == 0) slot->SessionId = ++st->NextSessionId;
                    slot->ClientNonce = clientNonce;
                    slot->RemoteEndpoint = sender;
                    slot->LastRecvMs = now;
                    slot->LastSendMs = now;
                    slot->PendingDisconnect = 0;
                    slot->IsClientSide = 0;
                    slot->IsSecureEstablished = 0;
                    slot->QueuedEventCount = 0;
                    slot->EventListHead = -1;
                    slot->EventListTail = -1;

                    InsertSessionMapEntry(st, slot->SessionId, slotIdx);
                    SetConnectionPayload(slot, payloadLen > 0 ? data + 7 : null, payloadLen);
                    EnsureConnectionPipelineBuffers(st, slot);

                    EnqueueAcceptLocked(st, slotIdx);
                    SendConnectionAcceptPacket(st, slot);
                    break;
                }

                case PktConnectionAccept:
                {
                    if (len < 11) return;
                    uint clientNonce = *(uint*)(data + 1);
                    uint serverSessionId = *(uint*)(data + 5);
                    ushort payloadLen = *(ushort*)(data + 9);
                    if (11 + payloadLen > len) return;

                    for (int i = 0; i < st->ConnectionCapacity; i++)
                    {
                        ConnectionSlot* slot = st->Connections + i;
                        if (slot->State == NetworkConnection.State.Connecting &&
                            slot->ClientNonce == clientNonce &&
                            slot->RemoteEndpoint.Equals(sender))
                        {
                            slot->State = NetworkConnection.State.Connected;
                            slot->SessionId = serverSessionId;
                            slot->LastRecvMs = now;
                            InsertSessionMapEntry(st, serverSessionId, i);
                            if (st->RelayStatus == RelayConnectionStatus.NotEstablished)
                                st->RelayStatus = RelayConnectionStatus.Established;

                            EnqueueEventLocked(
                                st,
                                slot,
                                NetworkEvent.Type.Connect,
                                new NetworkConnection(i, slot->Version),
                                NetworkPipeline.Null,
                                payloadLen > 0 ? data + 11 : null,
                                payloadLen);
                            return;
                        }
                    }
                    break;
                }

                case PktDisconnect:
                {
                    if (len < 6) return;
                    uint sessionId = *(uint*)(data + 1);
                    byte reason = data[5];

                    int idx = FindConnectedBySessionAndEndpoint(st, sessionId, ref sender);
                    if (idx < 0) return;

                    ConnectionSlot* slot = st->Connections + idx;
                    RemoveSessionMapEntry(st, sessionId, idx);
                    if (st->UsesDriverCrypto != 0 && sessionId != 0)
                        SecureSessionRegistry.Get(st->SecureContextHandle)?.RemovePeer(sessionId);
                    slot->State = NetworkConnection.State.Disconnected;
                    slot->PendingDisconnect = 0;
                    EnqueueEventLocked(
                        st,
                        slot,
                        NetworkEvent.Type.Disconnect,
                        new NetworkConnection(idx, slot->Version),
                        NetworkPipeline.Null,
                        &reason,
                        1);
                    break;
                }

                case PktHeartbeatPing:
                {
                    if (len < 13) return;
                    uint sessionId = *(uint*)(data + 1);
                    long echoTs = *(long*)(data + 5);
                    int idx = FindConnectedBySessionAndEndpoint(st, sessionId, ref sender);
                    if (idx < 0) return;
                    ConnectionSlot* slot = st->Connections + idx;
                    slot->LastRecvMs = now;
                    SendHeartbeatPacket(st, slot, PktHeartbeatPong, echoTs);
                    break;
                }

                case PktHeartbeatPong:
                {
                    if (len < 13) return;
                    uint sessionId = *(uint*)(data + 1);
                    long echoTs = *(long*)(data + 5);
                    int idx = FindConnectedBySessionAndEndpoint(st, sessionId, ref sender);
                    if (idx < 0) return;
                    ConnectionSlot* slot = st->Connections + idx;
                    slot->LastRecvMs = now;
                    long rtt = now - echoTs;
                    if (rtt < 0) rtt = 0;
                    RecordLatencySample(slot, (uint)rtt);
                    break;
                }

                case PktData:
                {
                    if (len < SystemHeaderSize) return;
                    uint sessionId = *(uint*)(data + 1);
                    byte pipeId = data[5];

                    int idx = FindConnectedBySessionAndEndpoint(st, sessionId, ref sender);
                    if (idx < 0) return;

                    ConnectionSlot* slot = st->Connections + idx;
                    slot->LastRecvMs = now;

                    byte* bodyPtr = data + SystemHeaderSize;
                    int bodyLen = len - SystemHeaderSize;

                    if (pipeId == 0)
                    {
                        EnqueueEventLocked(
                            st,
                            slot,
                            NetworkEvent.Type.Data,
                            new NetworkConnection(idx, slot->Version),
                            NetworkPipeline.Null,
                            bodyPtr,
                            bodyLen);
                    }
                    else if (pipeId <= st->PipelineCount)
                    {
                        ref PipelineDefinition def = ref st->Pipelines[pipeId - 1];
                        var inbound = new InboundRecvBuffer
                        {
                            buffer = bodyPtr,
                            bufferLength = bodyLen
                        };
                        RunRecvStageRecursive(st, slot, idx, pipeId, def.StageCount - 1, ref inbound, NetworkPipelineStage.Requests.None, now);
                    }
                    break;
                }
            }
        }

        private static bool SendSecureConnectionRequestPacket(DriverState* st, ConnectionSlot* slot)
        {
            var secCtx = SecureSessionRegistry.Get(st->SecureContextHandle);
            if (secCtx == null) return false;
            byte[] helloBlob = secCtx.BeginClientHandshake(slot->ClientNonce);
            if (helloBlob == null) return false;

            if (!st->SendQueue.EnqueuePacket(out PacketProcessor proc))
                return true; // transient queue full, will retry
            int payloadLen = slot->ConnectPayloadLen;
            int total = 9 + helloBlob.Length + payloadLen;
            if (total > proc.BytesAvailableAtEnd)
            {
                st->SendQueue.RollbackLastPacket();
                secCtx.RemovePendingHandshake(slot->ClientNonce);
                return false;
            }
            proc.EndpointRef = slot->RemoteEndpoint;
            byte* dst = (byte*)proc.GetUnsafePayloadPtr();
            dst[0] = (byte)(ProtocolMagic | PktSecureConnectRequest);
            *(uint*)(dst + 1) = slot->ClientNonce;
            *(ushort*)(dst + 5) = (ushort)helloBlob.Length;
            *(ushort*)(dst + 7) = (ushort)payloadLen;
            fixed (byte* hPtr = helloBlob)
                UnsafeUtility.MemCpy(dst + 9, hPtr, helloBlob.Length);
            if (payloadLen > 0)
                UnsafeUtility.MemCpy(dst + 9 + helloBlob.Length, slot->ConnectPayload, payloadLen);
            proc.SetLengthDirect(total);
            slot->LastSendMs = GetNowMs(st);
            return true;
        }

        private static void HandleSecureConnectRequest(DriverState* st, byte* data, int len, ref NetworkEndpoint sender, long now)
        {
            if (st->Listening == 0 || len < 9) return;
            uint clientNonce = *(uint*)(data + 1);
            ushort helloLen = *(ushort*)(data + 5);
            ushort payloadLen = *(ushort*)(data + 7);
            if (9 + helloLen + payloadLen > len) return;

            var secCtx = SecureSessionRegistry.Get(st->SecureContextHandle);
            if (secCtx == null || !secCtx.IsValidForServerHandshake)
            {
                SendSecureRejectPacket(st, ref sender, clientNonce, DisconnectReason.AuthenticationFailure);
                return;
            }

            // Re-send cached PktSecureConnectAccept if client retried after a lost Accept packet
            for (int i = 0; i < st->ConnectionCapacity; i++)
            {
                ConnectionSlot* ex = st->Connections + i;
                if (ex->State == NetworkConnection.State.Connected &&
                    ex->ClientNonce == clientNonce &&
                    ex->RemoteEndpoint.Equals(sender))
                {
                    ex->LastRecvMs = now;
                    if (secCtx.TryGetCachedServerHello(ex->SessionId, out byte[] cachedHello))
                        SendSecureAcceptPacket(st, ref sender, clientNonce, ex->SessionId, cachedHello);
                    return;
                }
            }

            byte[] helloBlob = new byte[helloLen];
            fixed (byte* dst = helloBlob)
                UnsafeUtility.MemCpy(dst, data + 9, helloLen);

            uint sessionId = ++st->NextSessionId;
            if (sessionId == 0) sessionId = ++st->NextSessionId;

            if (!secCtx.ProcessServerHandshake(clientNonce, sessionId, helloBlob, out byte[] serverHello))
            {
                SendSecureRejectPacket(st, ref sender, clientNonce, DisconnectReason.AuthenticationFailure);
                return;
            }

            int slotIdx = AllocateConnectionSlot(st);
            ConnectionSlot* slot = st->Connections + slotIdx;
            slot->State = NetworkConnection.State.Connected;
            slot->Version = slot->Version == 0 ? 1 : slot->Version + 1;
            slot->SessionId = sessionId;
            slot->ClientNonce = clientNonce;
            slot->RemoteEndpoint = sender;
            slot->LastRecvMs = now;
            slot->LastSendMs = now;
            slot->PendingDisconnect = 0;
            slot->IsClientSide = 0;
            slot->IsSecureEstablished = 1;
            slot->QueuedEventCount = 0;
            slot->EventListHead = -1;
            slot->EventListTail = -1;

            InsertSessionMapEntry(st, sessionId, slotIdx);
            SetConnectionPayload(slot, payloadLen > 0 ? data + 9 + helloLen : null, payloadLen);
            EnsureConnectionPipelineBuffers(st, slot);
            EnqueueAcceptLocked(st, slotIdx);

            SendSecureAcceptPacket(st, ref sender, clientNonce, sessionId, serverHello);
        }

        private static void SendSecureAcceptPacket(DriverState* st, ref NetworkEndpoint sender, uint clientNonce, uint sessionId, byte[] serverHello)
        {
            if (st->SendQueue.EnqueuePacket(out PacketProcessor proc))
            {
                int accLen = st->AcceptPayloadLen;
                int total = 13 + serverHello.Length + accLen;
                if (total <= proc.BytesAvailableAtEnd)
                {
                    proc.EndpointRef = sender;
                    byte* dst = (byte*)proc.GetUnsafePayloadPtr();
                    dst[0] = (byte)(ProtocolMagic | PktSecureConnectAccept);
                    *(uint*)(dst + 1) = clientNonce;
                    *(uint*)(dst + 5) = sessionId;
                    *(ushort*)(dst + 9) = (ushort)serverHello.Length;
                    *(ushort*)(dst + 11) = (ushort)accLen;
                    fixed (byte* shPtr = serverHello)
                        UnsafeUtility.MemCpy(dst + 13, shPtr, serverHello.Length);
                    if (accLen > 0)
                        UnsafeUtility.MemCpy(dst + 13 + serverHello.Length, st->AcceptPayload, accLen);
                    proc.SetLengthDirect(total);
                }
                else
                {
                    st->SendQueue.RollbackLastPacket();
                }
            }
        }

        private static void HandleSecureConnectAccept(DriverState* st, byte* data, int len, ref NetworkEndpoint sender, long now)
        {
            if (len < 13) return;
            uint clientNonce = *(uint*)(data + 1);
            uint sessionId = *(uint*)(data + 5);
            ushort serverHelloLen = *(ushort*)(data + 9);
            ushort accPayloadLen = *(ushort*)(data + 11);
            if (13 + serverHelloLen + accPayloadLen > len) return;

            for (int i = 0; i < st->ConnectionCapacity; i++)
            {
                ConnectionSlot* slot = st->Connections + i;
                if (slot->State == NetworkConnection.State.Connecting &&
                    slot->ClientNonce == clientNonce &&
                    slot->RemoteEndpoint.Equals(sender))
                {
                    var secCtx = SecureSessionRegistry.Get(st->SecureContextHandle);
                    byte[] serverHello = new byte[serverHelloLen];
                    fixed (byte* dst = serverHello)
                        UnsafeUtility.MemCpy(dst, data + 13, serverHelloLen);

                    if (secCtx == null || !secCtx.CompleteClientHandshake(clientNonce, sessionId, serverHello))
                    {
                        slot->State = NetworkConnection.State.Disconnected;
                        byte reason = (byte)DisconnectReason.AuthenticationFailure;
                        EnqueueEventLocked(st, slot, NetworkEvent.Type.Disconnect, new NetworkConnection(i, slot->Version), NetworkPipeline.Null, &reason, 1);
                        return;
                    }

                    slot->State = NetworkConnection.State.Connected;
                    slot->SessionId = sessionId;
                    slot->IsSecureEstablished = 1;
                    slot->LastRecvMs = now;
                    InsertSessionMapEntry(st, sessionId, i);
                    if (st->RelayStatus == RelayConnectionStatus.NotEstablished)
                        st->RelayStatus = RelayConnectionStatus.Established;
                    EnqueueEventLocked(
                        st,
                        slot,
                        NetworkEvent.Type.Connect,
                        new NetworkConnection(i, slot->Version),
                        NetworkPipeline.Null,
                        accPayloadLen > 0 ? data + 13 + serverHelloLen : null,
                        accPayloadLen);
                    return;
                }
            }
        }

        private static void HandleSecureConnectReject(DriverState* st, byte* data, int len, ref NetworkEndpoint sender)
        {
            if (len < 6) return;
            uint clientNonce = *(uint*)(data + 1);
            byte reason = data[5];
            for (int i = 0; i < st->ConnectionCapacity; i++)
            {
                ConnectionSlot* slot = st->Connections + i;
                if (slot->State == NetworkConnection.State.Connecting &&
                    slot->ClientNonce == clientNonce &&
                    slot->RemoteEndpoint.Equals(sender))
                {
                    if (st->UsesDriverCrypto != 0 && slot->ClientNonce != 0)
                        SecureSessionRegistry.Get(st->SecureContextHandle)?.RemovePendingHandshake(slot->ClientNonce);
                    slot->State = NetworkConnection.State.Disconnected;
                    EnqueueEventLocked(st, slot, NetworkEvent.Type.Disconnect, new NetworkConnection(i, slot->Version), NetworkPipeline.Null, &reason, 1);
                    return;
                }
            }
        }

        private static void SendSecureRejectPacket(DriverState* st, ref NetworkEndpoint target, uint clientNonce, DisconnectReason reason)
        {
            if (!st->SendQueue.EnqueuePacket(out PacketProcessor proc)) return;
            proc.EndpointRef = target;
            byte* dst = (byte*)proc.GetUnsafePayloadPtr();
            dst[0] = (byte)(ProtocolMagic | PktSecureConnectReject);
            *(uint*)(dst + 1) = clientNonce;
            dst[5] = (byte)reason;
            proc.SetLengthDirect(6);
        }

        private static bool EnqueuePossiblyEncryptedPacket(DriverState* st, ConnectionSlot* slot, byte* plainData, int plainLen)
        {
            if (!st->SendQueue.EnqueuePacket(out PacketProcessor proc))
                return false;
            proc.EndpointRef = slot->RemoteEndpoint;
            byte* dst = (byte*)proc.GetUnsafePayloadPtr();

            if (st->UsesDriverCrypto != 0 && slot->IsSecureEstablished != 0)
            {
                var secCtx = SecureSessionRegistry.Get(st->SecureContextHandle);
                if (secCtx == null || !secCtx.TryEncrypt(slot->SessionId, plainData, plainLen, dst + 5, proc.BytesAvailableAtEnd - 5, out int cipherLen))
                {
                    st->SendQueue.RollbackLastPacket();
                    return false;
                }
                dst[0] = (byte)(ProtocolMagic | PktSecureEncrypted);
                *(uint*)(dst + 1) = slot->SessionId;
                proc.SetLengthDirect(5 + cipherLen);
                slot->LastSendMs = GetNowMs(st);
                return true;
            }

            if (plainLen > proc.BytesAvailableAtEnd)
            {
                st->SendQueue.RollbackLastPacket();
                return false;
            }
            if (plainLen > 0)
                UnsafeUtility.MemCpy(dst, plainData, plainLen);
            proc.SetLengthDirect(plainLen);
            slot->LastSendMs = GetNowMs(st);
            return true;
        }

        private static void RecordLatencySample(ConnectionSlot* slot, uint rttMs)
        {
            slot->LatencyCurrent = rttMs;
            if (slot->LatencySamples == 0)
            {
                slot->LatencyMin = rttMs;
                slot->LatencyMax = rttMs;
                slot->LatencySmoothed = rttMs;
            }
            else
            {
                if (rttMs < slot->LatencyMin) slot->LatencyMin = rttMs;
                if (rttMs > slot->LatencyMax) slot->LatencyMax = rttMs;
                slot->LatencySmoothed = slot->LatencySmoothed * 0.875f + rttMs * 0.125f;
            }
            slot->LatencySamples++;
            slot->LatencySum += rttMs;
            slot->LatencySumSq += (double)rttMs * rttMs;
        }

        // O(1) open-addressed SessionId -> ConnectionSlot hash map
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int HashSessionId(uint sessionId, int mask)
        {
            uint h = sessionId * 2654435761u;
            return (int)(h & (uint)mask);
        }

        private static void RehashSessionMap(DriverState* st, int targetCap)
        {
            if (targetCap < 64) targetCap = 64;
            SessionMapEntry* newMap = (SessionMapEntry*)UnsafeUtility.Malloc((long)targetCap * sizeof(SessionMapEntry), UnsafeUtility.AlignOf<SessionMapEntry>(), Allocator.Persistent);
            UnsafeUtility.MemClear(newMap, (long)targetCap * sizeof(SessionMapEntry));

            int oldCap = st->SessionMapCapacity;
            SessionMapEntry* oldMap = st->SessionMap;
            int mask = targetCap - 1;
            int live = 0;
            for (int i = 0; i < oldCap; i++)
            {
                if (oldMap[i].State == 1)
                {
                    int idx = HashSessionId(oldMap[i].SessionId, mask);
                    while (newMap[idx].State == 1)
                        idx = (idx + 1) & mask;
                    newMap[idx] = oldMap[i];
                    live++;
                }
            }
            UnsafeUtility.Free(oldMap, Allocator.Persistent);
            st->SessionMap = newMap;
            st->SessionMapCapacity = targetCap;
            st->SessionMapLiveCount = live;
            st->SessionMapTombstones = 0;
        }

        private static void EnsureSessionMapCapacity(DriverState* st, int minSlots)
        {
            int targetCap = st->SessionMapCapacity;
            while (targetCap < minSlots * 4) targetCap <<= 1;
            if (targetCap != st->SessionMapCapacity)
            {
                RehashSessionMap(st, targetCap);
            }
            else if ((st->SessionMapLiveCount + st->SessionMapTombstones + 1) * 2 >= st->SessionMapCapacity)
            {
                // Purge tombstones (or grow if live occupancy itself is high)
                int nextCap = st->SessionMapLiveCount * 4 >= st->SessionMapCapacity ? st->SessionMapCapacity * 2 : st->SessionMapCapacity;
                RehashSessionMap(st, nextCap);
            }
        }

        private static void InsertSessionMapEntry(DriverState* st, uint sessionId, int slotIdx)
        {
            if (sessionId == 0) return;
            EnsureSessionMapCapacity(st, st->ConnectionCapacity);
            int mask = st->SessionMapCapacity - 1;
            int idx = HashSessionId(sessionId, mask);
            int firstTombstone = -1;
            for (int probe = 0; probe < st->SessionMapCapacity; probe++)
            {
                SessionMapEntry* e = st->SessionMap + idx;
                if (e->State == 0)
                {
                    if (firstTombstone >= 0)
                    {
                        st->SessionMap[firstTombstone] = new SessionMapEntry { SessionId = sessionId, SlotIdx = slotIdx, State = 1 };
                        if (st->SessionMapTombstones > 0) st->SessionMapTombstones--;
                    }
                    else
                    {
                        st->SessionMap[idx] = new SessionMapEntry { SessionId = sessionId, SlotIdx = slotIdx, State = 1 };
                    }
                    st->SessionMapLiveCount++;
                    return;
                }
                if (e->State == 2 && firstTombstone < 0)
                {
                    firstTombstone = idx;
                }
                else if (e->State == 1 && e->SessionId == sessionId && e->SlotIdx == slotIdx)
                {
                    return;
                }
                idx = (idx + 1) & mask;
            }
            if (firstTombstone >= 0)
            {
                st->SessionMap[firstTombstone] = new SessionMapEntry { SessionId = sessionId, SlotIdx = slotIdx, State = 1 };
                if (st->SessionMapTombstones > 0) st->SessionMapTombstones--;
                st->SessionMapLiveCount++;
            }
        }

        private static void RemoveSessionMapEntry(DriverState* st, uint sessionId, int slotIdx)
        {
            if (sessionId == 0 || st->SessionMap == null) return;
            int mask = st->SessionMapCapacity - 1;
            int idx = HashSessionId(sessionId, mask);
            for (int probe = 0; probe < st->SessionMapCapacity; probe++)
            {
                SessionMapEntry* e = st->SessionMap + idx;
                if (e->State == 0) return;
                if (e->State == 1 && e->SessionId == sessionId && e->SlotIdx == slotIdx)
                {
                    e->State = 2; // tombstone
                    if (st->SessionMapLiveCount > 0) st->SessionMapLiveCount--;
                    st->SessionMapTombstones++;
                    return;
                }
                idx = (idx + 1) & mask;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int FindConnectedBySessionAndEndpoint(DriverState* st, uint sessionId, ref NetworkEndpoint sender)
        {
            if (sessionId == 0 || st->SessionMap == null) return -1;
            int mask = st->SessionMapCapacity - 1;
            int idx = HashSessionId(sessionId, mask);
            for (int probe = 0; probe < st->SessionMapCapacity; probe++)
            {
                SessionMapEntry* e = st->SessionMap + idx;
                if (e->State == 0) return -1;
                if (e->State == 1 && e->SessionId == sessionId)
                {
                    int slotIdx = e->SlotIdx;
                    if ((uint)slotIdx < (uint)st->ConnectionCapacity)
                    {
                        ConnectionSlot* slot = st->Connections + slotIdx;
                        if (slot->State == NetworkConnection.State.Connected &&
                            slot->SessionId == sessionId &&
                            slot->RemoteEndpoint.Equals(sender))
                        {
                            return slotIdx;
                        }
                    }
                }
                idx = (idx + 1) & mask;
            }
            return -1;
        }

        private static void SendConnectionRequestPacket(DriverState* st, ConnectionSlot* slot)
        {
            if (!st->SendQueue.EnqueuePacket(out PacketProcessor proc))
                return;
            proc.EndpointRef = slot->RemoteEndpoint;
            byte* dst = (byte*)proc.GetUnsafePayloadPtr();
            int payloadLen = slot->ConnectPayloadLen;
            int maxPayload = proc.BytesAvailableAtEnd - 7;
            if (payloadLen > maxPayload) payloadLen = maxPayload;
            if (payloadLen < 0) payloadLen = 0;

            dst[0] = (byte)(ProtocolMagic | PktConnectionRequest);
            *(uint*)(dst + 1) = slot->ClientNonce;
            *(ushort*)(dst + 5) = (ushort)payloadLen;
            if (payloadLen > 0)
                UnsafeUtility.MemCpy(dst + 7, slot->ConnectPayload, payloadLen);
            proc.SetLengthDirect(7 + payloadLen);
            slot->LastSendMs = GetNowMs(st);
        }

        private static void SendConnectionAcceptPacket(DriverState* st, ConnectionSlot* slot)
        {
            if (!st->SendQueue.EnqueuePacket(out PacketProcessor proc))
                return;
            proc.EndpointRef = slot->RemoteEndpoint;
            byte* dst = (byte*)proc.GetUnsafePayloadPtr();
            int payloadLen = st->AcceptPayloadLen;
            int maxPayload = proc.BytesAvailableAtEnd - 11;
            if (payloadLen > maxPayload) payloadLen = maxPayload;
            if (payloadLen < 0) payloadLen = 0;

            dst[0] = (byte)(ProtocolMagic | PktConnectionAccept);
            *(uint*)(dst + 1) = slot->ClientNonce;
            *(uint*)(dst + 5) = slot->SessionId;
            *(ushort*)(dst + 9) = (ushort)payloadLen;
            if (payloadLen > 0)
                UnsafeUtility.MemCpy(dst + 11, st->AcceptPayload, payloadLen);
            proc.SetLengthDirect(11 + payloadLen);
            slot->LastSendMs = GetNowMs(st);
        }

        private static bool SendDisconnectPacket(DriverState* st, ConnectionSlot* slot, DisconnectReason reason)
        {
            byte* pkt = stackalloc byte[6];
            pkt[0] = (byte)(ProtocolMagic | PktDisconnect);
            *(uint*)(pkt + 1) = slot->SessionId;
            pkt[5] = (byte)reason;
            return EnqueuePossiblyEncryptedPacket(st, slot, pkt, 6);
        }

        private static void SendHeartbeatPacket(DriverState* st, ConnectionSlot* slot, byte pktType, long tsMs)
        {
            byte* pkt = stackalloc byte[13];
            pkt[0] = (byte)(ProtocolMagic | pktType);
            *(uint*)(pkt + 1) = slot->SessionId;
            *(long*)(pkt + 5) = tsMs;
            EnqueuePossiblyEncryptedPacket(st, slot, pkt, 13);
        }

        private static bool EnqueueDataDatagramLocked(DriverState* st, ConnectionSlot* slot, byte pipeId, byte* data, int len)
        {
            if (st->UsesDriverCrypto != 0 && slot->IsSecureEstablished != 0)
            {
                int plainLen = SystemHeaderSize + len;
                if (plainLen > st->TempScratchCapacity)
                    return false;
                st->TempScratch[0] = (byte)(ProtocolMagic | PktData);
                *(uint*)(st->TempScratch + 1) = slot->SessionId;
                st->TempScratch[5] = pipeId;
                if (len > 0)
                    UnsafeUtility.MemCpy(st->TempScratch + SystemHeaderSize, data, len);
                return EnqueuePossiblyEncryptedPacket(st, slot, st->TempScratch, plainLen);
            }

            if (!st->SendQueue.EnqueuePacket(out PacketProcessor proc))
                return false;
            if (SystemHeaderSize + len > proc.BytesAvailableAtEnd)
            {
                st->SendQueue.RollbackLastPacket();
                return false;
            }
            proc.EndpointRef = slot->RemoteEndpoint;
            byte* dst = (byte*)proc.GetUnsafePayloadPtr();
            dst[0] = (byte)(ProtocolMagic | PktData);
            *(uint*)(dst + 1) = slot->SessionId;
            dst[5] = pipeId;
            if (len > 0)
                UnsafeUtility.MemCpy(dst + SystemHeaderSize, data, len);
            proc.SetLengthDirect(SystemHeaderSize + len);
            slot->LastSendMs = GetNowMs(st);
            return true;
        }

        private static void CompactEventDataSlabLocked(DriverState* st)
        {
            int writePos = 0;
            int idx = st->EventGlobalHead;
            while (idx >= 0)
            {
                EventEntry* e = st->Events + idx;
                if (e->DataLength > 0)
                {
                    if (e->DataOffset != writePos)
                        UnsafeUtility.MemMove(st->EventDataSlab + writePos, st->EventDataSlab + e->DataOffset, e->DataLength);
                    e->DataOffset = writePos;
                    writePos += e->DataLength;
                }
                else
                {
                    e->DataOffset = 0;
                }
                idx = e->NextGlobal;
            }
            st->EventDataWritePos = writePos;
        }

        private static int AllocateEventEntryLocked(DriverState* st)
        {
            if (st->EventFreeHead < 0)
            {
                int oldCap = st->EventCapacity;
                int newCap = oldCap * 2;
                EventEntry* newArr = (EventEntry*)UnsafeUtility.Malloc((long)newCap * sizeof(EventEntry), UnsafeUtility.AlignOf<EventEntry>(), Allocator.Persistent);
                UnsafeUtility.MemCpy(newArr, st->Events, (long)oldCap * sizeof(EventEntry));
                UnsafeUtility.Free(st->Events, Allocator.Persistent);
                st->Events = newArr;
                st->EventCapacity = newCap;
                InitEventPool(st, oldCap, newCap);
                st->EventFreeHead = oldCap;
            }

            int slot = st->EventFreeHead;
            st->EventFreeHead = st->Events[slot].NextGlobal;
            return slot;
        }

        private static void FreeEventEntryLocked(DriverState* st, int idx)
        {
            st->Events[idx].Active = 0;
            st->Events[idx].NextGlobal = st->EventFreeHead;
            st->Events[idx].PrevGlobal = -1;
            st->Events[idx].NextForConn = -1;
            st->EventFreeHead = idx;
        }

        private static void EnqueueEventLocked(
            DriverState* st,
            ConnectionSlot* slot,
            NetworkEvent.Type type,
            NetworkConnection conn,
            NetworkPipeline pipe,
            byte* data,
            int length)
        {
            int entryIdx = AllocateEventEntryLocked(st);

            int dataOffset = 0;
            if (length > 0 && data != null)
            {
                if (st->EventDataWritePos + length > st->EventDataCapacity)
                {
                    int newSlabCap = st->EventDataCapacity * 2;
                    while (newSlabCap < st->EventDataWritePos + length) newSlabCap *= 2;
                    byte* newSlab = (byte*)UnsafeUtility.Malloc(newSlabCap, 16, Allocator.Persistent);
                    if (st->EventDataWritePos > 0)
                        UnsafeUtility.MemCpy(newSlab, st->EventDataSlab, st->EventDataWritePos);
                    UnsafeUtility.Free(st->EventDataSlab, Allocator.Persistent);
                    st->EventDataSlab = newSlab;
                    st->EventDataCapacity = newSlabCap;
                }
                dataOffset = st->EventDataWritePos;
                UnsafeUtility.MemCpy(st->EventDataSlab + dataOffset, data, length);
                st->EventDataWritePos += length;
            }

            EventEntry* e = st->Events + entryIdx;
            e->Type = type;
            e->Connection = conn;
            e->Pipeline = pipe;
            e->DataOffset = dataOffset;
            e->DataLength = length;
            e->Active = 1;
            e->NextGlobal = -1;
            e->PrevGlobal = st->EventGlobalTail;
            e->NextForConn = -1;

            // Link into global FIFO list in O(1)
            if (st->EventGlobalTail >= 0)
                st->Events[st->EventGlobalTail].NextGlobal = entryIdx;
            else
                st->EventGlobalHead = entryIdx;
            st->EventGlobalTail = entryIdx;
            st->EventActiveCount++;

            // Link into per-connection FIFO list in O(1)
            if (slot != null)
            {
                if (slot->EventListTail >= 0)
                    st->Events[slot->EventListTail].NextForConn = entryIdx;
                else
                    slot->EventListHead = entryIdx;
                slot->EventListTail = entryIdx;
                slot->QueuedEventCount++;
            }
        }

        private static void UnlinkGlobalEvent(DriverState* st, int idx)
        {
            EventEntry* e = st->Events + idx;
            int prev = e->PrevGlobal;
            int next = e->NextGlobal;
            if (prev >= 0)
                st->Events[prev].NextGlobal = next;
            else
                st->EventGlobalHead = next;

            if (next >= 0)
                st->Events[next].PrevGlobal = prev;
            else
                st->EventGlobalTail = prev;
        }

        public NetworkEvent.Type PopEvent(out NetworkConnection connection, out DataStreamReader reader)
        {
            return PopEvent(out connection, out reader, out _);
        }

        public NetworkEvent.Type PopEvent(out NetworkConnection connection, out DataStreamReader reader, out NetworkPipeline pipe)
        {
            connection = default;
            reader = default;
            pipe = default;
            if (m_State == null || m_State->EventGlobalHead < 0)
                return NetworkEvent.Type.Empty;

            DriverState* st = m_State;
            int idx = st->EventGlobalHead;
            EventEntry* entry = st->Events + idx;

            NetworkEvent.Type evType = entry->Type;
            connection = entry->Connection;
            pipe = entry->Pipeline;
            int dataOffset = entry->DataOffset;
            int dataLen = entry->DataLength;

            // Unlink from global list in O(1)
            UnlinkGlobalEvent(st, idx);

            // Unlink from connection's per-connection head in O(1)
            if (TryGetConnectionSlot(st, connection, out ConnectionSlot* slot))
            {
                if (slot->EventListHead == idx)
                {
                    slot->EventListHead = entry->NextForConn;
                    if (slot->EventListHead < 0)
                        slot->EventListTail = -1;
                }
                if (slot->QueuedEventCount > 0)
                    slot->QueuedEventCount--;
            }

            st->EventActiveCount--;
            FreeEventEntryLocked(st, idx);

            var arr = CollectionHelper.ConvertExistingDataToNativeArray<byte>(
                dataLen > 0 ? st->EventDataSlab + dataOffset : st->TempScratch,
                dataLen,
                AllocatorManager.None);
            reader = new DataStreamReader(arr);
            return evType;
        }

        public NetworkEvent.Type PopEventForConnection(NetworkConnection connection, out DataStreamReader reader)
        {
            return PopEventForConnection(connection, out reader, out _);
        }

        public NetworkEvent.Type PopEventForConnection(NetworkConnection connection, out DataStreamReader reader, out NetworkPipeline pipe)
        {
            reader = default;
            pipe = default;
            if (m_State == null || !connection.IsCreated)
                return NetworkEvent.Type.Empty;

            DriverState* st = m_State;
            if (!TryGetConnectionSlot(st, connection, out ConnectionSlot* slot) || slot->EventListHead < 0)
                return NetworkEvent.Type.Empty;

            // Strictly O(1) pop from per-connection head + O(1) doubly-linked global unlink!
            int idx = slot->EventListHead;
            EventEntry* entry = st->Events + idx;

            NetworkEvent.Type evType = entry->Type;
            pipe = entry->Pipeline;
            int dataOffset = entry->DataOffset;
            int dataLen = entry->DataLength;

            slot->EventListHead = entry->NextForConn;
            if (slot->EventListHead < 0)
                slot->EventListTail = -1;
            if (slot->QueuedEventCount > 0)
                slot->QueuedEventCount--;

            UnlinkGlobalEvent(st, idx);
            st->EventActiveCount--;
            FreeEventEntryLocked(st, idx);

            var arr = CollectionHelper.ConvertExistingDataToNativeArray<byte>(
                dataLen > 0 ? st->EventDataSlab + dataOffset : st->TempScratch,
                dataLen,
                AllocatorManager.None);
            reader = new DataStreamReader(arr);
            return evType;
        }

        private static int AllocateConnectionSlot(DriverState* st)
        {
            for (int i = 0; i < st->ConnectionCapacity; i++)
            {
                if (st->Connections[i].State == NetworkConnection.State.Disconnected &&
                    st->Connections[i].QueuedEventCount == 0)
                {
                    FreeConnectionBuffers(st->Connections + i);
                    return i;
                }
            }

            int oldCap = st->ConnectionCapacity;
            int newCap = oldCap * 2;
            ConnectionSlot* newArr = (ConnectionSlot*)UnsafeUtility.Malloc((long)newCap * sizeof(ConnectionSlot), UnsafeUtility.AlignOf<ConnectionSlot>(), Allocator.Persistent);
            UnsafeUtility.MemClear(newArr, (long)newCap * sizeof(ConnectionSlot));
            UnsafeUtility.MemCpy(newArr, st->Connections, (long)oldCap * sizeof(ConnectionSlot));
            for (int i = oldCap; i < newCap; i++)
            {
                newArr[i].EventListHead = -1;
                newArr[i].EventListTail = -1;
            }
            UnsafeUtility.Free(st->Connections, Allocator.Persistent);
            st->Connections = newArr;
            st->ConnectionCapacity = newCap;
            EnsureSessionMapCapacity(st, newCap);
            return oldCap;
        }

        private static void EnqueueAcceptLocked(DriverState* st, int slotIdx)
        {
            if (st->AcceptCount >= st->AcceptCapacity)
            {
                int newCap = st->AcceptCapacity * 2;
                int* newQ = (int*)UnsafeUtility.Malloc((long)newCap * sizeof(int), sizeof(int), Allocator.Persistent);
                for (int i = 0; i < st->AcceptCount; i++)
                    newQ[i] = st->AcceptQueue[(st->AcceptHead + i) % st->AcceptCapacity];
                UnsafeUtility.Free(st->AcceptQueue, Allocator.Persistent);
                st->AcceptQueue = newQ;
                st->AcceptHead = 0;
                st->AcceptTail = st->AcceptCount;
                st->AcceptCapacity = newCap;
            }
            st->AcceptQueue[st->AcceptTail] = slotIdx;
            st->AcceptTail = (st->AcceptTail + 1) % st->AcceptCapacity;
            st->AcceptCount++;
        }

        private static void SetConnectionPayload(ConnectionSlot* slot, byte* data, int len)
        {
            if (slot->ConnectPayload != null)
            {
                UnsafeUtility.Free(slot->ConnectPayload, Allocator.Persistent);
                slot->ConnectPayload = null;
                slot->ConnectPayloadLen = 0;
            }
            if (data != null && len > 0)
            {
                slot->ConnectPayload = (byte*)UnsafeUtility.Malloc(len, 8, Allocator.Persistent);
                UnsafeUtility.MemCpy(slot->ConnectPayload, data, len);
                slot->ConnectPayloadLen = len;
            }
        }

        private static void EnsureConnectionPipelineBuffers(DriverState* st, ConnectionSlot* slot)
        {
            int pipeCount = st->PipelineCount;
            if (pipeCount <= 0 || slot->AllocatedPipelines >= pipeCount)
                return;

            int oldPipes = slot->AllocatedPipelines;
            int totalSlots = pipeCount * MaxStagesPerPipeline;
            ConnStageBuffers* newBufs = (ConnStageBuffers*)UnsafeUtility.Malloc((long)totalSlots * sizeof(ConnStageBuffers), UnsafeUtility.AlignOf<ConnStageBuffers>(), Allocator.Persistent);
            UnsafeUtility.MemClear(newBufs, (long)totalSlots * sizeof(ConnStageBuffers));

            if (slot->PipelineBuffers != null && oldPipes > 0)
            {
                UnsafeUtility.MemCpy(newBufs, slot->PipelineBuffers, (long)(oldPipes * MaxStagesPerPipeline) * sizeof(ConnStageBuffers));
                UnsafeUtility.Free(slot->PipelineBuffers, Allocator.Persistent);
            }

            for (int p = oldPipes; p < pipeCount; p++)
            {
                ref PipelineDefinition def = ref st->Pipelines[p];
                for (int s = 0; s < def.StageCount; s++)
                {
                    ref RegisteredStage rs = ref st->Stages[def.StageRegIndices[s]];
                    ConnStageBuffers* b = newBufs + p * MaxStagesPerPipeline + s;

                    if (rs.Stage.SendCapacity > 0)
                    {
                        b->SendBuf = (byte*)UnsafeUtility.Malloc(rs.Stage.SendCapacity, 16, Allocator.Persistent);
                        b->SendLen = rs.Stage.SendCapacity;
                    }
                    if (rs.Stage.ReceiveCapacity > 0)
                    {
                        b->RecvBuf = (byte*)UnsafeUtility.Malloc(rs.Stage.ReceiveCapacity, 16, Allocator.Persistent);
                        b->RecvLen = rs.Stage.ReceiveCapacity;
                    }
                    if (rs.Stage.SharedStateCapacity > 0)
                    {
                        b->SharedBuf = (byte*)UnsafeUtility.Malloc(rs.Stage.SharedStateCapacity, 16, Allocator.Persistent);
                        b->SharedLen = rs.Stage.SharedStateCapacity;
                    }

                    if (rs.Stage.InitializeConnection.Ptr.IsCreated)
                    {
                        rs.Stage.InitializeConnection.Ptr.Invoke(
                            rs.StaticBuffer, rs.StaticBufferLength,
                            b->SendBuf, b->SendLen,
                            b->RecvBuf, b->RecvLen,
                            b->SharedBuf, b->SharedLen);
                    }
                }
            }

            slot->PipelineBuffers = newBufs;
            slot->AllocatedPipelines = pipeCount;
        }

        private static void FreeConnectionBuffers(ConnectionSlot* slot)
        {
            if (slot->ConnectPayload != null)
            {
                UnsafeUtility.Free(slot->ConnectPayload, Allocator.Persistent);
                slot->ConnectPayload = null;
                slot->ConnectPayloadLen = 0;
            }
            if (slot->PipelineBuffers != null)
            {
                int total = slot->AllocatedPipelines * MaxStagesPerPipeline;
                for (int i = 0; i < total; i++)
                {
                    ConnStageBuffers* b = slot->PipelineBuffers + i;
                    if (b->SendBuf != null) UnsafeUtility.Free(b->SendBuf, Allocator.Persistent);
                    if (b->RecvBuf != null) UnsafeUtility.Free(b->RecvBuf, Allocator.Persistent);
                    if (b->SharedBuf != null) UnsafeUtility.Free(b->SharedBuf, Allocator.Persistent);
                }
                UnsafeUtility.Free(slot->PipelineBuffers, Allocator.Persistent);
                slot->PipelineBuffers = null;
                slot->AllocatedPipelines = 0;
            }
            slot->EventListHead = -1;
            slot->EventListTail = -1;
            slot->LatencySamples = 0;
            slot->LatencyMin = 0;
            slot->LatencyMax = 0;
            slot->LatencyCurrent = 0;
            slot->LatencySmoothed = 0;
            slot->LatencySum = 0;
            slot->LatencySumSq = 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool TryGetConnectionSlot(DriverState* st, NetworkConnection conn, out ConnectionSlot* slot)
        {
            if (!conn.IsCreated || (uint)conn.m_InternalId >= (uint)st->ConnectionCapacity)
            {
                slot = null;
                return false;
            }
            ConnectionSlot* candidate = st->Connections + conn.m_InternalId;
            if (candidate->Version != conn.m_Version)
            {
                slot = null;
                return false;
            }
            slot = candidate;
            return true;
        }

        private static float NextDriverSimPercent(DriverState* st)
        {
            uint x = st->DriverSimRng;
            if (x == 0) x = 0x51A7B3C9u;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            st->DriverSimRng = x;
            return (x % 10000u) * 0.01f;
        }

        public Concurrent ToConcurrent()
        {
            return new Concurrent { m_State = m_State };
        }

        public void Dispose()
        {
            if (m_State == null)
                return;

            DriverState* st = m_State;
            m_State = null;

            DriverStateRegistry.Unregister(st->RegistryId);

            if (st->SecureContextHandle != 0)
            {
                SecureSessionRegistry.Release(st->SecureContextHandle);
                st->SecureContextHandle = 0;
            }

            if (st->InterfacePtr != null)
            {
                var ops = NetworkInterfaceVTableRegistry.Get(st->InterfaceOpsId);
                ops.Dispose(st->InterfacePtr);
                UnsafeUtility.Free(st->InterfacePtr, Allocator.Persistent);
                st->InterfacePtr = null;
            }

            if (st->Connections != null)
            {
                for (int i = 0; i < st->ConnectionCapacity; i++)
                    FreeConnectionBuffers(st->Connections + i);
                UnsafeUtility.Free(st->Connections, Allocator.Persistent);
                st->Connections = null;
            }

            if (st->SessionMap != null)
                UnsafeUtility.Free(st->SessionMap, Allocator.Persistent);

            if (st->Stages != null)
            {
                for (int i = 0; i < st->StageCount; i++)
                {
                    if (st->Stages[i].StaticBuffer != null)
                        UnsafeUtility.Free(st->Stages[i].StaticBuffer, Allocator.Persistent);
                }
                UnsafeUtility.Free(st->Stages, Allocator.Persistent);
                st->Stages = null;
            }

            if (st->Pipelines != null)
                UnsafeUtility.Free(st->Pipelines, Allocator.Persistent);
            if (st->AcceptPayload != null)
                UnsafeUtility.Free(st->AcceptPayload, Allocator.Persistent);
            if (st->AcceptQueue != null)
                UnsafeUtility.Free(st->AcceptQueue, Allocator.Persistent);
            if (st->Events != null)
                UnsafeUtility.Free(st->Events, Allocator.Persistent);
            if (st->EventDataSlab != null)
                UnsafeUtility.Free(st->EventDataSlab, Allocator.Persistent);
            if (st->TempScratch != null)
                UnsafeUtility.Free(st->TempScratch, Allocator.Persistent);
            if (st->DriverSimDelayMeta != null)
                UnsafeUtility.Free(st->DriverSimDelayMeta, Allocator.Persistent);
            if (st->DriverSimDelayData != null)
                UnsafeUtility.Free(st->DriverSimDelayData, Allocator.Persistent);

            if (st->SendHandles != null)
            {
                for (int i = 0; i < MaxInFlightSendHandles; i++)
                {
                    if (st->SendHandles[i].Buffer != null)
                        UnsafeUtility.Free(st->SendHandles[i].Buffer, Allocator.Persistent);
                }
                UnsafeUtility.Free(st->SendHandles, Allocator.Persistent);
            }

            st->ReceiveQueue.Dispose();
            st->SendQueue.Dispose();
            st->ReceiveResult.Dispose();
            st->Settings.Dispose();

            UnsafeUtility.Free(st, Allocator.Persistent);
        }

        public struct Concurrent
        {
            [NativeDisableUnsafePtrRestriction]
            internal DriverState* m_State;

            public int BeginSend(NetworkConnection connection, out DataStreamWriter writer, int requiredPayloadSize = 0)
            {
                var d = new NetworkDriver { m_State = m_State };
                return d.BeginSend(connection, out writer, requiredPayloadSize);
            }

            public int BeginSend(NetworkPipeline pipe, NetworkConnection connection, out DataStreamWriter writer, int requiredPayloadSize = 0)
            {
                var d = new NetworkDriver { m_State = m_State };
                return d.BeginSend(pipe, connection, out writer, requiredPayloadSize);
            }

            public int EndSend(DataStreamWriter writer)
            {
                if (m_State == null)
                    return (int)StatusCode.NetworkStateMismatch;
                return EndSendStatic(m_State, writer);
            }

            public void AbortSend(DataStreamWriter writer)
            {
                if (m_State == null) return;
                AbortSendStatic(m_State, writer);
            }

            public NetworkConnection.State GetConnectionState(NetworkConnection id)
            {
                var d = new NetworkDriver { m_State = m_State };
                return d.GetConnectionState(id);
            }

            public int MaxHeaderSize(NetworkPipeline pipe)
            {
                var d = new NetworkDriver { m_State = m_State };
                return d.MaxHeaderSize(pipe);
            }

            public int GetMaxSupportedMessageSize(NetworkConnection connection)
            {
                var d = new NetworkDriver { m_State = m_State };
                return d.GetMaxSupportedMessageSize(connection);
            }

            public int GetMaxSupportedPayloadSize(NetworkConnection connection, NetworkPipeline pipe)
            {
                var d = new NetworkDriver { m_State = m_State };
                return d.GetMaxSupportedPayloadSize(connection, pipe);
            }

            public NetworkEvent.Type PopEventForConnection(NetworkConnection connection, out DataStreamReader reader)
            {
                return PopEventForConnection(connection, out reader, out _);
            }

            public NetworkEvent.Type PopEventForConnection(NetworkConnection connection, out DataStreamReader reader, out NetworkPipeline pipe)
            {
                reader = default;
                pipe = default;
                if (m_State == null) return NetworkEvent.Type.Empty;
                Lock(m_State);
                try
                {
                    var d = new NetworkDriver { m_State = m_State };
                    return d.PopEventForConnection(connection, out reader, out pipe);
                }
                finally
                {
                    Unlock(m_State);
                }
            }
        }
    }
}
