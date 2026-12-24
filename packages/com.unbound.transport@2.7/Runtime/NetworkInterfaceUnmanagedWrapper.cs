// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.InteropServices;
using Unity.Jobs;

namespace Unity.Networking.Transport
{
    public struct NetworkInterfaceUnmanagedWrapper<T> : INetworkInterface where T : INetworkInterface
    {
        private GCHandle m_Handle;

        internal NetworkInterfaceUnmanagedWrapper(T managedInterface)
        {
            m_Handle = GCHandle.Alloc(managedInterface);
        }

        private T Target => m_Handle.IsAllocated ? (T)m_Handle.Target : default;

        public NetworkEndpoint LocalEndpoint => m_Handle.IsAllocated ? Target.LocalEndpoint : default;

        public int Initialize(ref NetworkSettings settings, ref int packetPadding)
        {
            if (!m_Handle.IsAllocated) return -1;
            T target = Target;
            int res = target.Initialize(ref settings, ref packetPadding);
            m_Handle.Target = target;
            return res;
        }

        public int Bind(NetworkEndpoint endpoint)
        {
            if (!m_Handle.IsAllocated) return -1;
            T target = Target;
            int res = target.Bind(endpoint);
            m_Handle.Target = target;
            return res;
        }

        public int Listen()
        {
            if (!m_Handle.IsAllocated) return -1;
            T target = Target;
            int res = target.Listen();
            m_Handle.Target = target;
            return res;
        }

        public JobHandle ScheduleReceive(ref ReceiveJobArguments receiveJobArguments, JobHandle dep)
        {
            if (!m_Handle.IsAllocated) return dep;
            T target = Target;
            JobHandle h = target.ScheduleReceive(ref receiveJobArguments, dep);
            m_Handle.Target = target;
            return h;
        }

        public JobHandle ScheduleSend(ref SendJobArguments sendJobArguments, JobHandle dep)
        {
            if (!m_Handle.IsAllocated) return dep;
            T target = Target;
            JobHandle h = target.ScheduleSend(ref sendJobArguments, dep);
            m_Handle.Target = target;
            return h;
        }

        public void Dispose()
        {
            if (m_Handle.IsAllocated)
            {
                T target = Target;
                target?.Dispose();
                m_Handle.Free();
            }
        }
    }

    public static class ManagedNetworkInterfaceExtensions
    {
        public static NetworkInterfaceUnmanagedWrapper<T> WrapToUnmanaged<T>(this T networkInterface) where T : INetworkInterface
        {
            return new NetworkInterfaceUnmanagedWrapper<T>(networkInterface);
        }
    }
}
