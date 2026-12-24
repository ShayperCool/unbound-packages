// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using Unity.Collections.LowLevel.Unsafe;

namespace Unity.Networking.Transport.Relay
{
    public enum RelayConnectionStatus : int
    {
        NotEstablished = 0,
        Established = 1,
        AllocationInvalid = 2,
        NotUsingRelay = 3
    }

    public unsafe struct RelayAllocationId : IEquatable<RelayAllocationId>, IComparable<RelayAllocationId>
    {
        public const int k_Length = 16;
        public fixed byte Value[k_Length];

        public static RelayAllocationId FromByteArray(byte[] data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            fixed (byte* ptr = data)
                return FromBytePointer(ptr, data.Length);
        }

        public static RelayAllocationId FromBytePointer(byte* dataPtr, int length)
        {
            RelayAllocationId id = default;
            if (dataPtr != null && length > 0)
            {
                int copy = length < k_Length ? length : k_Length;
                UnsafeUtility.MemCpy(id.Value, dataPtr, copy);
            }
            return id;
        }

        public int CompareTo(RelayAllocationId other)
        {
            for (int i = 0; i < k_Length; i++)
            {
                int cmp = Value[i].CompareTo(other.Value[i]);
                if (cmp != 0) return cmp;
            }
            return 0;
        }

        public bool Equals(RelayAllocationId other)
        {
            for (int i = 0; i < k_Length; i++)
            {
                if (Value[i] != other.Value[i]) return false;
            }
            return true;
        }

        public override bool Equals(object other)
        {
            return other is RelayAllocationId id && Equals(id);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                for (int i = 0; i < k_Length; i++)
                    hash = hash * 31 + Value[i];
                return hash;
            }
        }

        public static bool operator ==(RelayAllocationId lhs, RelayAllocationId rhs) => lhs.Equals(rhs);
        public static bool operator !=(RelayAllocationId lhs, RelayAllocationId rhs) => !lhs.Equals(rhs);
    }

    public unsafe struct RelayConnectionData
    {
        public const int k_Length = 255;
        public fixed byte Value[k_Length];

        public static RelayConnectionData FromByteArray(byte[] data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            fixed (byte* ptr = data)
                return FromBytePointer(ptr, data.Length);
        }

        public static RelayConnectionData FromBytePointer(byte* dataPtr, int length)
        {
            RelayConnectionData cd = default;
            if (dataPtr != null && length > 0)
            {
                int copy = length < k_Length ? length : k_Length;
                UnsafeUtility.MemCpy(cd.Value, dataPtr, copy);
            }
            return cd;
        }
    }

    public unsafe struct RelayHMACKey
    {
        public const int k_Length = 64;
        public fixed byte Value[k_Length];

        public static RelayHMACKey FromByteArray(byte[] data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            fixed (byte* ptr = data)
                return FromBytePointer(ptr, data.Length);
        }

        public static RelayHMACKey FromBytePointer(byte* data, int length)
        {
            RelayHMACKey key = default;
            if (data != null && length > 0)
            {
                int copy = length < k_Length ? length : k_Length;
                UnsafeUtility.MemCpy(key.Value, data, copy);
            }
            return key;
        }
    }

    public struct RelayServerData
    {
        public NetworkEndpoint Endpoint;
        public ushort Nonce;
        public RelayAllocationId AllocationId;
        public RelayConnectionData ConnectionData;
        public RelayConnectionData HostConnectionData;
        public RelayHMACKey HMACKey;
        public readonly byte IsSecure;
        public readonly byte IsWebSocket;

        public RelayServerData(
            string host,
            ushort port,
            byte[] allocationId,
            byte[] connectionData,
            byte[] hostConnectionData,
            byte[] key,
            bool isSecure)
            : this(host, port, allocationId, connectionData, hostConnectionData, key, isSecure, false)
        {
        }

        public RelayServerData(
            string host,
            ushort port,
            byte[] allocationId,
            byte[] connectionData,
            byte[] hostConnectionData,
            byte[] key,
            bool isSecure,
            bool isWebSocket)
        {
            if (!NetworkEndpoint.TryParse(host, port, out Endpoint))
            {
                // Fallback for hostnames in offline construction
                Endpoint = NetworkEndpoint.AnyIpv4.WithPort(port);
            }
            Nonce = 0;
            AllocationId = allocationId != null ? RelayAllocationId.FromByteArray(allocationId) : default;
            ConnectionData = connectionData != null ? RelayConnectionData.FromByteArray(connectionData) : default;
            HostConnectionData = hostConnectionData != null ? RelayConnectionData.FromByteArray(hostConnectionData) : default;
            HMACKey = key != null ? RelayHMACKey.FromByteArray(key) : default;
            IsSecure = isSecure ? (byte)1 : (byte)0;
            IsWebSocket = isWebSocket ? (byte)1 : (byte)0;
        }

        public RelayServerData(
            ref NetworkEndpoint endpoint,
            ushort nonce,
            ref RelayAllocationId allocationId,
            ref RelayConnectionData connectionData,
            ref RelayConnectionData hostConnectionData,
            ref RelayHMACKey key,
            bool isSecure)
            : this(ref endpoint, nonce, ref allocationId, ref connectionData, ref hostConnectionData, ref key, isSecure, false)
        {
        }

        public RelayServerData(
            ref NetworkEndpoint endpoint,
            ushort nonce,
            ref RelayAllocationId allocationId,
            ref RelayConnectionData connectionData,
            ref RelayConnectionData hostConnectionData,
            ref RelayHMACKey key,
            bool isSecure,
            bool isWebSocket)
        {
            Endpoint = endpoint;
            Nonce = nonce;
            AllocationId = allocationId;
            ConnectionData = connectionData;
            HostConnectionData = hostConnectionData;
            HMACKey = key;
            IsSecure = isSecure ? (byte)1 : (byte)0;
            IsWebSocket = isWebSocket ? (byte)1 : (byte)0;
        }

        public void IncrementNonce()
        {
            unchecked
            {
                Nonce++;
            }
        }
    }

    [Serializable]
    public struct RelayNetworkParameter : INetworkParameter
    {
        public RelayServerData ServerData;
        public int RelayConnectionTimeMS;

        public bool Validate()
        {
            return RelayConnectionTimeMS > 0 && ServerData.Endpoint.IsValid;
        }
    }

    public static class RelayParameterExtensions
    {
        public static RelayNetworkParameter GetRelayParameters(this ref NetworkSettings settings)
        {
            if (settings.TryGet(out RelayNetworkParameter param))
                return param;
            return default;
        }

        public static ref NetworkSettings WithRelayParameters(
            this ref NetworkSettings settings,
            ref RelayServerData serverData,
            int relayConnectionTimeMS = 3000)
        {
            var param = new RelayNetworkParameter
            {
                ServerData = serverData,
                RelayConnectionTimeMS = relayConnectionTimeMS
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }
    }

    public static class NetworkDriverRelayExtensions
    {
        public static NetworkConnection Connect(this NetworkDriver driver)
        {
            if (!driver.IsCreated)
                return default;
            var settings = driver.CurrentSettings;
            if (!settings.TryGet(out RelayNetworkParameter relayParam))
                return default;
            return driver.Connect(relayParam.ServerData.Endpoint);
        }

        public static RelayConnectionStatus GetRelayConnectionStatus(this NetworkDriver driver)
        {
            if (!driver.IsCreated)
                return RelayConnectionStatus.NotUsingRelay;
            var settings = driver.CurrentSettings;
            if (!settings.TryGet(out RelayNetworkParameter _))
                return RelayConnectionStatus.NotUsingRelay;
            return driver.GetRelayStatusInternal();
        }
    }
}
