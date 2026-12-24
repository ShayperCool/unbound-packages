// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Collections;

namespace Unity.Networking.Transport
{
    [StructLayout(LayoutKind.Explicit)]
    public struct NetworkEvent
    {
        public enum Type : short
        {
            Empty = 0,
            Data = 1,
            Connect = 2,
            Disconnect = 3
        }
    }

    public struct NetworkConnection : IEquatable<NetworkConnection>
    {
        public enum State : int
        {
            Disconnected = 0,
            Disconnecting = 1,
            Connecting = 2,
            Connected = 3
        }

        internal int m_InternalId;
        internal int m_Version;
        internal int m_DriverId;

        internal NetworkConnection(int internalId, int version, int driverId = 0)
        {
            m_InternalId = internalId;
            m_Version = version;
            m_DriverId = driverId;
        }

        public bool IsCreated
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => m_Version > 0;
        }

        public State GetState(NetworkDriver driver) => driver.GetConnectionState(this);

        public int Disconnect(NetworkDriver driver) => driver.Disconnect(this);

        public int Close(NetworkDriver driver) => driver.CloseConnectionInternal(this);

        public NetworkEvent.Type PopEvent(NetworkDriver driver, out DataStreamReader stream)
            => driver.PopEventForConnection(this, out stream);

        public NetworkEvent.Type PopEvent(NetworkDriver driver, out DataStreamReader stream, out NetworkPipeline pipeline)
            => driver.PopEventForConnection(this, out stream, out pipeline);

        public FixedString128Bytes ToFixedString()
        {
            FixedString128Bytes fs = default;
            fs.Append("Conn(");
            fs.Append(m_InternalId);
            fs.Append(':');
            fs.Append(m_Version);
            if (m_DriverId != 0)
            {
                fs.Append("@D");
                fs.Append(m_DriverId);
            }
            fs.Append(')');
            return fs;
        }

        public override string ToString() => ToFixedString().ToString();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(NetworkConnection o)
            => m_InternalId == o.m_InternalId && m_Version == o.m_Version && m_DriverId == o.m_DriverId;

        public override bool Equals(object o) => o is NetworkConnection other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + m_InternalId;
                h = h * 31 + m_Version;
                h = h * 31 + m_DriverId;
                return h;
            }
        }

        public static bool operator ==(NetworkConnection lhs, NetworkConnection rhs) => lhs.Equals(rhs);
        public static bool operator !=(NetworkConnection lhs, NetworkConnection rhs) => !lhs.Equals(rhs);
    }
}
