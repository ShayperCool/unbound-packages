// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Networking.Transport.Error;

namespace Unity.Networking.Transport
{
    public unsafe struct MultiNetworkDriver : IDisposable
    {
        public const int MaxDriverCount = 4;

        internal struct MultiState
        {
            public int DriverCount;
            public NetworkDriver Driver0;
            public NetworkDriver Driver1;
            public NetworkDriver Driver2;
            public NetworkDriver Driver3;
        }

        [NativeDisableUnsafePtrRestriction]
        internal MultiState* m_State;

        public bool IsCreated => m_State != null;
        public int DriverCount => m_State != null ? m_State->DriverCount : 0;

        public static MultiNetworkDriver Create()
        {
            MultiState* st = (MultiState*)UnsafeUtility.Malloc(sizeof(MultiState), UnsafeUtility.AlignOf<MultiState>(), Allocator.Persistent);
            UnsafeUtility.MemClear(st, sizeof(MultiState));
            return new MultiNetworkDriver { m_State = st };
        }

        private static ref NetworkDriver GetDriverRef(MultiState* st, int zeroBasedIndex)
        {
            switch (zeroBasedIndex)
            {
                case 0: return ref st->Driver0;
                case 1: return ref st->Driver1;
                case 2: return ref st->Driver2;
                case 3: return ref st->Driver3;
                default: throw new ArgumentOutOfRangeException(nameof(zeroBasedIndex));
            }
        }

        public int AddDriver(NetworkDriver driver)
        {
            if (m_State == null)
                throw new InvalidOperationException("MultiNetworkDriver is not created.");
            if (!driver.IsCreated)
                throw new ArgumentException("Cannot add an uncreated NetworkDriver.");
            if (m_State->DriverCount >= MaxDriverCount)
                throw new InvalidOperationException($"Cannot add more than {MaxDriverCount} drivers to MultiNetworkDriver.");

            if (m_State->DriverCount > 0)
            {
                int expectedPipes = m_State->Driver0.PipelineCountInternal;
                if (driver.PipelineCountInternal != expectedPipes)
                    throw new InvalidOperationException("All drivers in MultiNetworkDriver must have matching pipeline counts.");
            }

            int idx = m_State->DriverCount++;
            GetDriverRef(m_State, idx) = driver;
            return idx + 1; // 1-based driver ID
        }

        public NetworkDriver GetDriver(int id)
        {
            if (m_State == null || id < 1 || id > m_State->DriverCount)
                throw new ArgumentOutOfRangeException(nameof(id));
            return GetDriverRef(m_State, id - 1);
        }

        public NetworkDriver GetDriverForConnection(NetworkConnection connection)
        {
            if (m_State == null || !connection.IsCreated)
                return default;
            int id = connection.m_DriverId;
            if (id < 1 || id > m_State->DriverCount)
                return default;
            return GetDriverRef(m_State, id - 1);
        }

        public void RegisterPipelineStage<T>(T stage) where T : unmanaged, INetworkPipelineStage
        {
            if (m_State == null)
                throw new InvalidOperationException("MultiNetworkDriver is not created.");
            for (int i = 0; i < m_State->DriverCount; i++)
                GetDriverRef(m_State, i).RegisterPipelineStage(stage);
        }

        public NetworkPipeline CreatePipeline(params Type[] stages)
        {
            if (m_State == null || m_State->DriverCount == 0)
                return NetworkPipeline.Null;
            NetworkPipeline result = NetworkPipeline.Null;
            for (int i = 0; i < m_State->DriverCount; i++)
                result = GetDriverRef(m_State, i).CreatePipeline(stages);
            return result;
        }

        public NetworkPipeline CreatePipeline(NativeArray<NetworkPipelineStageId> stages)
        {
            if (m_State == null || m_State->DriverCount == 0)
                return NetworkPipeline.Null;
            NetworkPipeline result = NetworkPipeline.Null;
            for (int i = 0; i < m_State->DriverCount; i++)
                result = GetDriverRef(m_State, i).CreatePipeline(stages);
            return result;
        }

        public NetworkConnection Accept()
        {
            return Accept(out _);
        }

        public NetworkConnection Accept(out NativeArray<byte> payload)
        {
            payload = default;
            if (m_State == null)
                return default;
            for (int i = 0; i < m_State->DriverCount; i++)
            {
                NetworkConnection conn = GetDriverRef(m_State, i).Accept(out payload);
                if (conn.IsCreated)
                {
                    conn.m_DriverId = i + 1;
                    return conn;
                }
            }
            return default;
        }

        public NetworkConnection Connect(int driverId, NetworkEndpoint endpoint)
        {
            return Connect(driverId, endpoint, default);
        }

        public NetworkConnection Connect(int driverId, NetworkEndpoint endpoint, NativeArray<byte> payload)
        {
            if (m_State == null || driverId < 1 || driverId > m_State->DriverCount)
                throw new ArgumentOutOfRangeException(nameof(driverId));
            NetworkConnection conn = GetDriverRef(m_State, driverId - 1).Connect(endpoint, payload);
            if (conn.IsCreated)
                conn.m_DriverId = driverId;
            return conn;
        }

        public void Disconnect(NetworkConnection connection)
        {
            if (m_State == null || !connection.IsCreated) return;
            int id = connection.m_DriverId;
            if (id >= 1 && id <= m_State->DriverCount)
                GetDriverRef(m_State, id - 1).Disconnect(connection);
        }

        public NetworkConnection.State GetConnectionState(NetworkConnection connection)
        {
            if (m_State == null || !connection.IsCreated)
                return NetworkConnection.State.Disconnected;
            int id = connection.m_DriverId;
            if (id < 1 || id > m_State->DriverCount)
                return NetworkConnection.State.Disconnected;
            return GetDriverRef(m_State, id - 1).GetConnectionState(connection);
        }

        public NetworkEndpoint GetRemoteEndpoint(NetworkConnection connection)
        {
            if (m_State == null || !connection.IsCreated)
                return default;
            int id = connection.m_DriverId;
            if (id < 1 || id > m_State->DriverCount)
                return default;
            return GetDriverRef(m_State, id - 1).GetRemoteEndpoint(connection);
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
            int id = connection.m_DriverId;
            if (id < 1 || id > m_State->DriverCount)
                return (int)StatusCode.NetworkIdMismatch;
            return GetDriverRef(m_State, id - 1).BeginSend(pipe, connection, out writer, requiredPayloadSize);
        }

        public int EndSend(DataStreamWriter writer)
        {
            if (m_State == null)
                return (int)StatusCode.NetworkStateMismatch;
            return NetworkDriver.EndSendStatic(null, writer);
        }

        public void AbortSend(DataStreamWriter writer)
        {
            NetworkDriver.AbortSendStatic(null, writer);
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
            if (m_State == null)
                return NetworkEvent.Type.Empty;

            for (int i = 0; i < m_State->DriverCount; i++)
            {
                NetworkEvent.Type ev = GetDriverRef(m_State, i).PopEvent(out connection, out reader, out pipe);
                if (ev != NetworkEvent.Type.Empty)
                {
                    connection.m_DriverId = i + 1;
                    return ev;
                }
            }
            return NetworkEvent.Type.Empty;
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
            int id = connection.m_DriverId;
            if (id < 1 || id > m_State->DriverCount)
                return NetworkEvent.Type.Empty;
            return GetDriverRef(m_State, id - 1).PopEventForConnection(connection, out reader, out pipe);
        }

        public JobHandle ScheduleUpdate(JobHandle dependency = default)
        {
            dependency.Complete();
            if (m_State == null)
                return default;
            for (int i = 0; i < m_State->DriverCount; i++)
                GetDriverRef(m_State, i).ScheduleUpdate().Complete();
            return default;
        }

        public JobHandle ScheduleFlushSend(JobHandle dependency = default)
        {
            dependency.Complete();
            if (m_State == null)
                return default;
            for (int i = 0; i < m_State->DriverCount; i++)
                GetDriverRef(m_State, i).ScheduleFlushSend().Complete();
            return default;
        }

        public Concurrent ToConcurrent()
        {
            return new Concurrent { m_State = m_State };
        }

        public void Dispose()
        {
            if (m_State == null)
                return;
            for (int i = 0; i < m_State->DriverCount; i++)
            {
                ref NetworkDriver drv = ref GetDriverRef(m_State, i);
                if (drv.IsCreated)
                    drv.Dispose();
            }
            UnsafeUtility.Free(m_State, Allocator.Persistent);
            m_State = null;
        }

        public struct Concurrent
        {
            [NativeDisableUnsafePtrRestriction]
            internal MultiState* m_State;

            public int BeginSend(NetworkConnection connection, out DataStreamWriter writer, int requiredPayloadSize = 0)
            {
                return BeginSend(NetworkPipeline.Null, connection, out writer, requiredPayloadSize);
            }

            public int BeginSend(NetworkPipeline pipe, NetworkConnection connection, out DataStreamWriter writer, int requiredPayloadSize = 0)
            {
                writer = default;
                if (m_State == null) return (int)StatusCode.NetworkStateMismatch;
                int id = connection.m_DriverId;
                if (id < 1 || id > m_State->DriverCount) return (int)StatusCode.NetworkIdMismatch;
                return GetDriverRef(m_State, id - 1).ToConcurrent().BeginSend(pipe, connection, out writer, requiredPayloadSize);
            }

            public int EndSend(DataStreamWriter writer)
            {
                if (m_State == null) return (int)StatusCode.NetworkStateMismatch;
                return NetworkDriver.EndSendStatic(null, writer);
            }

            public void AbortSend(DataStreamWriter writer)
            {
                NetworkDriver.AbortSendStatic(null, writer);
            }

            public NetworkConnection.State GetConnectionState(NetworkConnection connection)
            {
                if (m_State == null || !connection.IsCreated) return NetworkConnection.State.Disconnected;
                int id = connection.m_DriverId;
                if (id < 1 || id > m_State->DriverCount) return NetworkConnection.State.Disconnected;
                return GetDriverRef(m_State, id - 1).GetConnectionState(connection);
            }

            public NetworkEvent.Type PopEventForConnection(NetworkConnection connection, out DataStreamReader reader)
            {
                return PopEventForConnection(connection, out reader, out _);
            }

            public NetworkEvent.Type PopEventForConnection(NetworkConnection connection, out DataStreamReader reader, out NetworkPipeline pipe)
            {
                reader = default;
                pipe = default;
                if (m_State == null || !connection.IsCreated) return NetworkEvent.Type.Empty;
                int id = connection.m_DriverId;
                if (id < 1 || id > m_State->DriverCount) return NetworkEvent.Type.Empty;
                return GetDriverRef(m_State, id - 1).ToConcurrent().PopEventForConnection(connection, out reader, out pipe);
            }
        }
    }
}
