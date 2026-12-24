// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.CompilerServices;
using System.Threading;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace Unity.Networking.Transport
{
    public interface INetworkParameter
    {
        bool Validate();
    }

    public struct NetworkParameterConstants
    {
        public const int ConnectTimeoutMS = 1000;
        public const int MaxConnectAttempts = 60;
        public const int DisconnectTimeoutMS = 30000;
        public const int HeartbeatTimeoutMS = 500;
        public const int ReconnectionTimeoutMS = 2000;
        public const int ReceiveQueueCapacity = 512;
        public const int SendQueueCapacity = 512;
        public const int MTU = 1400;
        public const int MaxMessageSize = 1400;
    }

    internal static class ParameterTypeRegistry
    {
        private static int s_NextId;

        internal static class Slot<T> where T : unmanaged, INetworkParameter
        {
            public static readonly int Id = Interlocked.Increment(ref s_NextId);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetId<T>() where T : unmanaged, INetworkParameter => Slot<T>.Id;
    }

    public unsafe struct NetworkSettings : IDisposable
    {
        internal struct EntryHeader
        {
            public int TypeId;
            public int ByteSize;
            public int ByteOffset;
        }

        internal struct SettingsStorage
        {
            public EntryHeader* Entries;
            public int EntryCount;
            public int EntryCapacity;
            public byte* Data;
            public int DataLength;
            public int DataCapacity;
            public Allocator Allocator;
        }

        [NativeDisableUnsafePtrRestriction]
        internal SettingsStorage* m_Storage;
        internal byte m_IsReadOnly;

        public bool IsCreated => m_Storage != null;

        public NetworkSettings(Allocator allocator)
        {
            m_Storage = (SettingsStorage*)UnsafeUtility.Malloc(sizeof(SettingsStorage), UnsafeUtility.AlignOf<SettingsStorage>(), allocator);
            UnsafeUtility.MemClear(m_Storage, sizeof(SettingsStorage));
            m_Storage->Allocator = allocator;
            m_IsReadOnly = 0;
        }

        internal NetworkSettings Clone(Allocator allocator)
        {
            var copy = new NetworkSettings(allocator);
            if (m_Storage == null) return copy;

            if (m_Storage->EntryCount > 0)
            {
                copy.EnsureEntryCapacity(m_Storage->EntryCount);
                UnsafeUtility.MemCpy(copy.m_Storage->Entries, m_Storage->Entries, (long)m_Storage->EntryCount * sizeof(EntryHeader));
                copy.m_Storage->EntryCount = m_Storage->EntryCount;
            }
            if (m_Storage->DataLength > 0)
            {
                copy.EnsureDataCapacity(m_Storage->DataLength);
                UnsafeUtility.MemCpy(copy.m_Storage->Data, m_Storage->Data, m_Storage->DataLength);
                copy.m_Storage->DataLength = m_Storage->DataLength;
            }
            return copy;
        }

        public NetworkSettings AsReadOnly()
        {
            NetworkSettings ro = this;
            ro.m_IsReadOnly = 1;
            return ro;
        }

        public void AddRawParameterStruct<T>(ref T parameter) where T : unmanaged, INetworkParameter
        {
            if (m_Storage == null)
                throw new InvalidOperationException("NetworkSettings is not created.");
            if (m_IsReadOnly != 0)
                throw new InvalidOperationException("Cannot modify a read-only NetworkSettings instance.");
            if (!parameter.Validate())
                throw new ArgumentException($"Invalid network parameter of type {typeof(T).Name}.");

            int typeId = ParameterTypeRegistry.GetId<T>();
            int size = sizeof(T);

            // Replace existing parameter of same type if present
            for (int i = 0; i < m_Storage->EntryCount; i++)
            {
                if (m_Storage->Entries[i].TypeId == typeId)
                {
                    if (m_Storage->Entries[i].ByteSize == size)
                    {
                        UnsafeUtility.MemCpy(m_Storage->Data + m_Storage->Entries[i].ByteOffset, UnsafeUtility.AddressOf(ref parameter), size);
                        return;
                    }
                }
            }

            EnsureEntryCapacity(m_Storage->EntryCount + 1);
            int alignedOffset = (m_Storage->DataLength + 7) & ~7;
            EnsureDataCapacity(alignedOffset + size);

            UnsafeUtility.MemCpy(m_Storage->Data + alignedOffset, UnsafeUtility.AddressOf(ref parameter), size);
            m_Storage->Entries[m_Storage->EntryCount++] = new EntryHeader
            {
                TypeId = typeId,
                ByteSize = size,
                ByteOffset = alignedOffset
            };
            m_Storage->DataLength = alignedOffset + size;
        }

        public bool TryGet<T>(out T parameter) where T : unmanaged, INetworkParameter
        {
            parameter = default;
            if (m_Storage == null)
                return false;

            int typeId = ParameterTypeRegistry.GetId<T>();
            int size = sizeof(T);
            for (int i = 0; i < m_Storage->EntryCount; i++)
            {
                if (m_Storage->Entries[i].TypeId == typeId && m_Storage->Entries[i].ByteSize == size)
                {
                    UnsafeUtility.MemCpy(UnsafeUtility.AddressOf(ref parameter), m_Storage->Data + m_Storage->Entries[i].ByteOffset, size);
                    return true;
                }
            }
            return false;
        }

        public void Dispose()
        {
            if (m_Storage == null)
                return;
            if (m_IsReadOnly != 0)
                return;

            Allocator alloc = m_Storage->Allocator;
            if (alloc != Allocator.None && alloc != Allocator.Invalid)
            {
                if (m_Storage->Entries != null)
                    UnsafeUtility.Free(m_Storage->Entries, alloc);
                if (m_Storage->Data != null)
                    UnsafeUtility.Free(m_Storage->Data, alloc);
                UnsafeUtility.Free(m_Storage, alloc);
            }
            m_Storage = null;
        }

        private void EnsureEntryCapacity(int needed)
        {
            if (needed <= m_Storage->EntryCapacity) return;
            int newCap = m_Storage->EntryCapacity == 0 ? 8 : m_Storage->EntryCapacity * 2;
            while (newCap < needed) newCap *= 2;
            Allocator alloc = m_Storage->Allocator;
            EntryHeader* newBuf = (EntryHeader*)UnsafeUtility.Malloc((long)newCap * sizeof(EntryHeader), UnsafeUtility.AlignOf<EntryHeader>(), alloc);
            if (m_Storage->Entries != null)
            {
                UnsafeUtility.MemCpy(newBuf, m_Storage->Entries, (long)m_Storage->EntryCount * sizeof(EntryHeader));
                UnsafeUtility.Free(m_Storage->Entries, alloc);
            }
            m_Storage->Entries = newBuf;
            m_Storage->EntryCapacity = newCap;
        }

        private void EnsureDataCapacity(int needed)
        {
            if (needed <= m_Storage->DataCapacity) return;
            int newCap = m_Storage->DataCapacity == 0 ? 256 : m_Storage->DataCapacity * 2;
            while (newCap < needed) newCap *= 2;
            Allocator alloc = m_Storage->Allocator;
            byte* newBuf = (byte*)UnsafeUtility.Malloc(newCap, 8, alloc);
            if (m_Storage->Data != null)
            {
                UnsafeUtility.MemCpy(newBuf, m_Storage->Data, m_Storage->DataLength);
                UnsafeUtility.Free(m_Storage->Data, alloc);
            }
            m_Storage->Data = newBuf;
            m_Storage->DataCapacity = newCap;
        }
    }

    [Serializable]
    public struct NetworkConfigParameter : INetworkParameter
    {
        public int connectTimeoutMS;
        public int maxConnectAttempts;
        public int disconnectTimeoutMS;
        public int heartbeatTimeoutMS;
        public int reconnectionTimeoutMS;
        public int maxFrameTimeMS;
        public int fixedFrameTimeMS;
        public int receiveQueueCapacity;
        public int sendQueueCapacity;
        public int maxMessageSize;
        public bool performPathMtuDiscovery;

        internal static NetworkConfigParameter Default => new NetworkConfigParameter
        {
            connectTimeoutMS = NetworkParameterConstants.ConnectTimeoutMS,
            maxConnectAttempts = NetworkParameterConstants.MaxConnectAttempts,
            disconnectTimeoutMS = NetworkParameterConstants.DisconnectTimeoutMS,
            heartbeatTimeoutMS = NetworkParameterConstants.HeartbeatTimeoutMS,
            reconnectionTimeoutMS = NetworkParameterConstants.ReconnectionTimeoutMS,
            maxFrameTimeMS = 0,
            fixedFrameTimeMS = 0,
            receiveQueueCapacity = NetworkParameterConstants.ReceiveQueueCapacity,
            sendQueueCapacity = NetworkParameterConstants.SendQueueCapacity,
            maxMessageSize = NetworkParameterConstants.MaxMessageSize,
            performPathMtuDiscovery = false
        };

        public bool Validate()
        {
            return connectTimeoutMS > 0
                && maxConnectAttempts > 0
                && disconnectTimeoutMS > 0
                && heartbeatTimeoutMS >= 0
                && reconnectionTimeoutMS >= 0
                && maxFrameTimeMS >= 0
                && fixedFrameTimeMS >= 0
                && receiveQueueCapacity > 0
                && sendQueueCapacity > 0
                && maxMessageSize >= 508
                && maxMessageSize <= 65507;
        }
    }

    public static class CommonNetworkParametersExtensions
    {
        public static ref NetworkSettings WithNetworkConfigParameters(
            this ref NetworkSettings settings,
            int connectTimeoutMS,
            int maxConnectAttempts,
            int disconnectTimeoutMS,
            int heartbeatTimeoutMS,
            int reconnectionTimeoutMS,
            int maxFrameTimeMS,
            int fixedFrameTimeMS,
            int receiveQueueCapacity,
            int sendQueueCapacity,
            bool performPathMtuDiscovery)
        {
            return ref settings.WithNetworkConfigParameters(
                connectTimeoutMS: connectTimeoutMS,
                maxConnectAttempts: maxConnectAttempts,
                disconnectTimeoutMS: disconnectTimeoutMS,
                heartbeatTimeoutMS: heartbeatTimeoutMS,
                reconnectionTimeoutMS: reconnectionTimeoutMS,
                maxFrameTimeMS: maxFrameTimeMS,
                fixedFrameTimeMS: fixedFrameTimeMS,
                receiveQueueCapacity: receiveQueueCapacity,
                sendQueueCapacity: sendQueueCapacity,
                maxMessageSize: NetworkParameterConstants.MaxMessageSize,
                performPathMtuDiscovery: performPathMtuDiscovery);
        }

        public static ref NetworkSettings WithNetworkConfigParameters(
            this ref NetworkSettings settings,
            int connectTimeoutMS = NetworkParameterConstants.ConnectTimeoutMS,
            int maxConnectAttempts = NetworkParameterConstants.MaxConnectAttempts,
            int disconnectTimeoutMS = NetworkParameterConstants.DisconnectTimeoutMS,
            int heartbeatTimeoutMS = NetworkParameterConstants.HeartbeatTimeoutMS,
            int reconnectionTimeoutMS = NetworkParameterConstants.ReconnectionTimeoutMS,
            int maxFrameTimeMS = 0,
            int fixedFrameTimeMS = 0,
            int receiveQueueCapacity = NetworkParameterConstants.ReceiveQueueCapacity,
            int sendQueueCapacity = NetworkParameterConstants.SendQueueCapacity,
            int maxMessageSize = NetworkParameterConstants.MaxMessageSize,
            bool performPathMtuDiscovery = false)
        {
            var param = new NetworkConfigParameter
            {
                connectTimeoutMS = connectTimeoutMS,
                maxConnectAttempts = maxConnectAttempts,
                disconnectTimeoutMS = disconnectTimeoutMS,
                heartbeatTimeoutMS = heartbeatTimeoutMS,
                reconnectionTimeoutMS = reconnectionTimeoutMS,
                maxFrameTimeMS = maxFrameTimeMS,
                fixedFrameTimeMS = fixedFrameTimeMS,
                receiveQueueCapacity = receiveQueueCapacity,
                sendQueueCapacity = sendQueueCapacity,
                maxMessageSize = maxMessageSize,
                performPathMtuDiscovery = performPathMtuDiscovery
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static NetworkConfigParameter GetNetworkConfigParameters(this ref NetworkSettings settings)
        {
            if (settings.TryGet(out NetworkConfigParameter param))
                return param;
            return NetworkConfigParameter.Default;
        }
    }

    [Obsolete("To set receiveQueueCapacity and sendQueueCapacity parameters use NetworkConfigParameter", false)]
    public struct BaselibNetworkParameter : INetworkParameter
    {
        public int receiveQueueCapacity;
        public int sendQueueCapacity;
        public uint maximumPayloadSize;

        public bool Validate()
        {
            return receiveQueueCapacity >= 0 && sendQueueCapacity >= 0;
        }
    }

    public static class BaselibNetworkParameterExtensions
    {
        [Obsolete("To set receiveQueueCapacity and sendQueueCapacity parameters use WithNetworkConfigParameters()", false)]
        public static ref NetworkSettings WithBaselibNetworkInterfaceParameters(
            this ref NetworkSettings settings,
            int receiveQueueCapacity = 0,
            int sendQueueCapacity = 0,
            uint maximumPayloadSize = 0)
        {
            var param = new BaselibNetworkParameter
            {
                receiveQueueCapacity = receiveQueueCapacity,
                sendQueueCapacity = sendQueueCapacity,
                maximumPayloadSize = maximumPayloadSize
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }
    }

    [Serializable]
    public struct NetworkSimulatorParameter : INetworkParameter
    {
        public float ReceivePacketLossPercent;
        public float SendPacketLossPercent;
        public uint SendDelayMS;
        public uint SendJitterMS;
        public float SendDuplicatePercent;
        public float ReceiveMtu;

        public bool Validate()
        {
            return ReceivePacketLossPercent >= 0f && ReceivePacketLossPercent <= 100f
                && SendPacketLossPercent >= 0f && SendPacketLossPercent <= 100f
                && SendDuplicatePercent >= 0f && SendDuplicatePercent <= 100f
                && ReceiveMtu >= 0f;
        }
    }

    public static class NetworkSimulatorParameterExtensions
    {
        public static ref NetworkSettings WithNetworkSimulatorParameters(
            this ref NetworkSettings settings,
            float receivePacketLossPercent = 0f,
            float sendPacketLossPercent = 0f,
            uint sendDelayMS = 0,
            uint sendJitterMS = 0,
            float sendDuplicatePercent = 0f,
            int receiveMtu = 0)
        {
            var param = new NetworkSimulatorParameter
            {
                ReceivePacketLossPercent = receivePacketLossPercent,
                SendPacketLossPercent = sendPacketLossPercent,
                SendDelayMS = sendDelayMS,
                SendJitterMS = sendJitterMS,
                SendDuplicatePercent = sendDuplicatePercent,
                ReceiveMtu = receiveMtu
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static void ModifyNetworkSimulatorParameters(this NetworkDriver driver, NetworkSimulatorParameter newParams)
        {
            if (!newParams.Validate())
                throw new ArgumentException("Invalid NetworkSimulatorParameter.");
            driver.ApplyDriverSimulatorParameters(newParams);
        }
    }

    [Serializable]
    public struct WebSocketParameter : INetworkParameter
    {
        public FixedString128Bytes Path;

        public bool Validate()
        {
            return true;
        }
    }

    public static class WebSocketParameterExtensions
    {
        public static ref NetworkSettings WithWebSocketParameters(
            this ref NetworkSettings settings,
            FixedString128Bytes path = default)
        {
            var param = new WebSocketParameter
            {
                Path = path.Length > 0 ? path : new FixedString128Bytes("/")
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static WebSocketParameter GetWebSocketParameters(this ref NetworkSettings settings)
        {
            if (settings.TryGet(out WebSocketParameter param))
                return param;
            return new WebSocketParameter { Path = new FixedString128Bytes("/") };
        }
    }

    [Serializable]
    internal struct StreamSegmentationParameter : INetworkParameter
    {
        public bool Validate() => true;
    }
}

namespace Unity.Networking.Transport.Logging
{
    [Serializable]
    public struct LoggingParameter : INetworkParameter
    {
        public FixedString32Bytes DriverName;

        public bool Validate() => true;
    }

    public static class LoggingParameterExtensions
    {
        public static ref NetworkSettings WithLoggingParameters(
            this ref NetworkSettings settings,
            FixedString32Bytes driverName)
        {
            var param = new LoggingParameter { DriverName = driverName };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }
    }
}
