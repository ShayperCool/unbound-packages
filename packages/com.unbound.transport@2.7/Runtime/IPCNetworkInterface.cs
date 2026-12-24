// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.CompilerServices;
using System.Threading;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Networking.Transport.Error;
using UnityEngine;

namespace Unity.Networking.Transport
{
    internal static unsafe class IPCManager
    {
        internal struct PacketMeta
        {
            public NetworkEndpoint Sender;
            public int Length;
        }

        internal struct Mailbox
        {
            public int InUse;
            public int SpinLock;
            public NetworkEndpoint BoundEndpoint;
            public byte* DataSlab;
            public PacketMeta* Meta;
            public int Head;
            public int Tail;
            public int Count;
            public int Capacity;
            public int MaxPacketSize;
        }

        private const int MaxMailboxes = 128;
        private static int s_RegistryLock;
        private static IntPtr s_MailboxesPtr;
        private static Mailbox* Mailboxes
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (Mailbox*)Volatile.Read(ref s_MailboxesPtr);
        }
        private static ushort s_NextEphemeralPort = 10000;

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void RegisterEditorReset()
        {
            UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(UnityEditor.PlayModeStateChange state)
        {
            if (state == UnityEditor.PlayModeStateChange.ExitingPlayMode ||
                state == UnityEditor.PlayModeStateChange.ExitingEditMode)
            {
                ResetAll();
            }
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void OnSubsystemReset()
        {
            ResetAll();
        }

        private static void EnsureInitialized()
        {
            if (Mailboxes == null)
            {
                Mailbox* ptr = (Mailbox*)UnsafeUtility.Malloc((long)MaxMailboxes * sizeof(Mailbox), UnsafeUtility.AlignOf<Mailbox>(), Allocator.Persistent);
                UnsafeUtility.MemClear(ptr, (long)MaxMailboxes * sizeof(Mailbox));
                if (Interlocked.CompareExchange(ref s_MailboxesPtr, (IntPtr)ptr, IntPtr.Zero) != IntPtr.Zero)
                {
                    UnsafeUtility.Free(ptr, Allocator.Persistent);
                }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void LockRegistry()
        {
            while (Interlocked.CompareExchange(ref s_RegistryLock, 1, 0) != 0)
                Thread.SpinWait(1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void UnlockRegistry()
        {
            Volatile.Write(ref s_RegistryLock, 0);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void LockMailbox(Mailbox* mb)
        {
            while (Interlocked.CompareExchange(ref mb->SpinLock, 1, 0) != 0)
                Thread.SpinWait(1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void UnlockMailbox(Mailbox* mb)
        {
            Volatile.Write(ref mb->SpinLock, 0);
        }

        public static void ResetAll()
        {
            Mailbox* mailboxes = Mailboxes;
            if (mailboxes == null) return;
            LockRegistry();
            try
            {
                for (int i = 0; i < MaxMailboxes; i++)
                {
                    Mailbox* mb = mailboxes + i;
                    if (Volatile.Read(ref mb->InUse) != 0)
                    {
                        LockMailbox(mb);
                        Volatile.Write(ref mb->InUse, 0);
                        FreeMailboxBuffers(mb);
                        UnlockMailbox(mb);
                    }
                }
                s_NextEphemeralPort = 10000;
            }
            finally
            {
                UnlockRegistry();
            }
        }

        private static void FreeMailboxBuffers(Mailbox* mb)
        {
            if (mb->DataSlab != null)
            {
                UnsafeUtility.Free(mb->DataSlab, Allocator.Persistent);
                mb->DataSlab = null;
            }
            if (mb->Meta != null)
            {
                UnsafeUtility.Free(mb->Meta, Allocator.Persistent);
                mb->Meta = null;
            }
            mb->Head = 0;
            mb->Tail = 0;
            mb->Count = 0;
            mb->Capacity = 0;
        }

        public static int Bind(NetworkEndpoint requested, int capacity, int maxPacketSize, ref int existingSlot, out NetworkEndpoint boundEndpoint)
        {
            EnsureInitialized();
            boundEndpoint = default;
            if (!requested.IsValid)
                return (int)StatusCode.NetworkArgumentMismatch;

            if (capacity < 64) capacity = 64;
            if (maxPacketSize < 1536) maxPacketSize = 1536;

            LockRegistry();
            try
            {
                Mailbox* mailboxes = Mailboxes;
                if (existingSlot >= 0 && existingSlot < MaxMailboxes)
                {
                    Mailbox* oldMb = mailboxes + existingSlot;
                    LockMailbox(oldMb);
                    Volatile.Write(ref oldMb->InUse, 0);
                    FreeMailboxBuffers(oldMb);
                    UnlockMailbox(oldMb);
                    existingSlot = -1;
                }

                NetworkEndpoint target = requested;
                if (target.Port == 0)
                {
                    ushort candidate = s_NextEphemeralPort;
                    bool foundPort = false;
                    for (int attempt = 0; attempt < 55000; attempt++)
                    {
                        if (candidate < 10000 || candidate > 65000) candidate = 10000;
                        ushort p = candidate++;
                        if (!IsPortBoundLocked(target.Family, p))
                        {
                            target.Port = p;
                            s_NextEphemeralPort = candidate;
                            foundPort = true;
                            break;
                        }
                    }
                    if (!foundPort)
                        return (int)StatusCode.NetworkSocketError;
                }
                else
                {
                    if (IsEndpointBoundLocked(target))
                        return (int)StatusCode.NetworkSocketError;
                }

                int slot = -1;
                for (int i = 0; i < MaxMailboxes; i++)
                {
                    if (mailboxes[i].InUse == 0)
                    {
                        slot = i;
                        break;
                    }
                }
                if (slot < 0)
                    return (int)StatusCode.NetworkSocketError;

                Mailbox* mb = mailboxes + slot;
                LockMailbox(mb);
                mb->BoundEndpoint = target;
                mb->Capacity = capacity;
                mb->MaxPacketSize = maxPacketSize;
                mb->DataSlab = (byte*)UnsafeUtility.Malloc((long)capacity * maxPacketSize, 16, Allocator.Persistent);
                mb->Meta = (PacketMeta*)UnsafeUtility.Malloc((long)capacity * sizeof(PacketMeta), UnsafeUtility.AlignOf<PacketMeta>(), Allocator.Persistent);
                mb->Head = 0;
                mb->Tail = 0;
                mb->Count = 0;
                Volatile.Write(ref mb->InUse, 1);
                UnlockMailbox(mb);

                existingSlot = slot;
                boundEndpoint = target;
                return (int)StatusCode.Success;
            }
            finally
            {
                UnlockRegistry();
            }
        }

        public static void Unbind(ref int slot)
        {
            Mailbox* mailboxes = Mailboxes;
            if (mailboxes == null || slot < 0 || slot >= MaxMailboxes)
            {
                slot = -1;
                return;
            }
            LockRegistry();
            try
            {
                Mailbox* mb = mailboxes + slot;
                if (Volatile.Read(ref mb->InUse) != 0)
                {
                    LockMailbox(mb);
                    Volatile.Write(ref mb->InUse, 0);
                    FreeMailboxBuffers(mb);
                    UnlockMailbox(mb);
                }
                slot = -1;
            }
            finally
            {
                UnlockRegistry();
            }
        }

        public static void Deliver(ref NetworkEndpoint sender, ref NetworkEndpoint destination, void* data, int length)
        {
            Mailbox* mailboxes = Mailboxes;
            if (mailboxes == null || data == null || length <= 0)
                return;

            // Find destination mailbox (fast linear scan over <= 128 slots, zero-alloc)
            for (int i = 0; i < MaxMailboxes; i++)
            {
                Mailbox* mb = mailboxes + i;
                if (Volatile.Read(ref mb->InUse) == 0) continue;
                if (!EndpointsMatch(ref mb->BoundEndpoint, ref destination)) continue;

                LockMailbox(mb);
                bool delivered = false;
                if (Volatile.Read(ref mb->InUse) != 0 &&
                    EndpointsMatch(ref mb->BoundEndpoint, ref destination) &&
                    mb->DataSlab != null &&
                    mb->Meta != null)
                {
                    if (mb->Count < mb->Capacity && length <= mb->MaxPacketSize)
                    {
                        int idx = mb->Tail;
                        mb->Meta[idx].Sender = sender;
                        mb->Meta[idx].Length = length;
                        UnsafeUtility.MemCpy(mb->DataSlab + (long)idx * mb->MaxPacketSize, data, length);
                        mb->Tail = (idx + 1) % mb->Capacity;
                        mb->Count++;
                    }
                    delivered = true;
                }
                UnlockMailbox(mb);
                if (delivered)
                    return;
            }
        }

        public static void Drain(int slot, ref PacketsQueue dstQueue)
        {
            Mailbox* mailboxes = Mailboxes;
            if (mailboxes == null || slot < 0 || slot >= MaxMailboxes || !dstQueue.IsCreated)
                return;

            Mailbox* mb = mailboxes + slot;
            if (mb->InUse == 0) return;

            LockMailbox(mb);
            try
            {
                if (mb->InUse == 0) return;
                while (mb->Count > 0 && dstQueue.Count < dstQueue.Capacity)
                {
                    int idx = mb->Head;
                    int len = mb->Meta[idx].Length;
                    if (!dstQueue.EnqueuePacket(out PacketProcessor proc))
                        break;
                    proc.EndpointRef = mb->Meta[idx].Sender;
                    if (len > 0 && len <= proc.BytesAvailableAtEnd)
                        proc.AppendToPayload(mb->DataSlab + (long)idx * mb->MaxPacketSize, len);
                    mb->Head = (idx + 1) % mb->Capacity;
                    mb->Count--;
                }
            }
            finally
            {
                UnlockMailbox(mb);
            }
        }

        private static bool IsPortBoundLocked(NetworkFamily family, ushort port)
        {
            Mailbox* mailboxes = Mailboxes;
            for (int i = 0; i < MaxMailboxes; i++)
            {
                if (mailboxes[i].InUse != 0 &&
                    mailboxes[i].BoundEndpoint.Family == family &&
                    mailboxes[i].BoundEndpoint.Port == port)
                    return true;
            }
            return false;
        }

        private static bool IsEndpointBoundLocked(NetworkEndpoint ep)
        {
            Mailbox* mailboxes = Mailboxes;
            for (int i = 0; i < MaxMailboxes; i++)
            {
                if (mailboxes[i].InUse != 0 && EndpointsMatch(ref mailboxes[i].BoundEndpoint, ref ep))
                    return true;
            }
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool EndpointsMatch(ref NetworkEndpoint bound, ref NetworkEndpoint dest)
        {
            if (bound.Port != dest.Port || bound.Family != dest.Family)
                return false;
            if (bound.IsAny || dest.IsAny)
                return true;
            return bound.Equals(dest);
        }
    }

    [BurstCompile]
    public unsafe struct IPCNetworkInterface : INetworkInterface
    {
        internal struct IpcState
        {
            public int MailboxSlot;
            public NetworkEndpoint LocalEndpoint;
            public int ReceiveQueueCapacity;
            public int MaxMessageSize;
            public int CryptoExtraSize;
            public byte Bound;
            public byte Listening;
        }

        [NativeDisableUnsafePtrRestriction]
        internal IpcState* m_State;

        public NetworkEndpoint LocalEndpoint => m_State != null ? m_State->LocalEndpoint : default;

        public int Initialize(ref NetworkSettings settings, ref int packetPadding)
        {
            if (m_State == null)
            {
                m_State = (IpcState*)UnsafeUtility.Malloc(sizeof(IpcState), UnsafeUtility.AlignOf<IpcState>(), Allocator.Persistent);
                UnsafeUtility.MemClear(m_State, sizeof(IpcState));
                m_State->MailboxSlot = -1;
            }
            var cfg = settings.IsCreated ? settings.GetNetworkConfigParameters() : NetworkConfigParameter.Default;
            m_State->ReceiveQueueCapacity = cfg.receiveQueueCapacity > 0 ? cfg.receiveQueueCapacity : NetworkParameterConstants.ReceiveQueueCapacity;
            m_State->MaxMessageSize = cfg.maxMessageSize > 0 ? cfg.maxMessageSize : NetworkParameterConstants.MaxMessageSize;
            m_State->CryptoExtraSize = (settings.IsCreated && settings.TryGet(out TLS.SecureNetworkProtocolParameter _)) ? 4096 : 0;
            return (int)StatusCode.Success;
        }

        public int Bind(NetworkEndpoint endpoint)
        {
            if (m_State == null)
            {
                int padding = 0;
                NetworkSettings empty = default;
                Initialize(ref empty, ref padding);
            }
            m_State->Bound = 0;
            m_State->Listening = 0;
            m_State->LocalEndpoint = default;

            // If AnyIpv4/AnyIpv6 is passed, bind loopback address for clean reply routing
            NetworkEndpoint bindEp = endpoint;
            if (bindEp.IsAny)
            {
                ushort p = bindEp.Port;
                bindEp = bindEp.Family == NetworkFamily.Ipv6 ? NetworkEndpoint.LoopbackIpv6.WithPort(p) : NetworkEndpoint.LoopbackIpv4.WithPort(p);
            }
            int res = IPCManager.Bind(
                bindEp,
                m_State->ReceiveQueueCapacity,
                m_State->MaxMessageSize + 256 + m_State->CryptoExtraSize,
                ref m_State->MailboxSlot,
                out m_State->LocalEndpoint);
            if (res == 0)
                m_State->Bound = 1;
            return res;
        }

        public int Listen()
        {
            if (m_State == null || m_State->Bound == 0)
                return (int)StatusCode.NetworkStateMismatch;
            m_State->Listening = 1;
            return (int)StatusCode.Success;
        }

        public JobHandle ScheduleReceive(ref ReceiveJobArguments arguments, JobHandle dep)
        {
            dep.Complete();
            if (m_State == null || m_State->Bound == 0)
                return default;
            IPCManager.Drain(m_State->MailboxSlot, ref arguments.ReceiveQueue);
            arguments.ReceiveResult.ErrorCode = 0;
            return default;
        }

        public JobHandle ScheduleSend(ref SendJobArguments arguments, JobHandle dep)
        {
            dep.Complete();
            if (m_State == null || m_State->Bound == 0 || !arguments.SendQueue.IsCreated)
                return default;

            int count = arguments.SendQueue.Count;
            NetworkEndpoint local = m_State->LocalEndpoint;
            for (int i = 0; i < count; i++)
            {
                var proc = arguments.SendQueue[i];
                if (proc.IsDropped || proc.Length <= 0)
                    continue;
                IPCManager.Deliver(ref local, ref proc.EndpointRef, proc.GetUnsafePayloadPtr(), proc.Length);
            }
            return default;
        }

        public void Dispose()
        {
            if (m_State == null)
                return;
            IPCManager.Unbind(ref m_State->MailboxSlot);
            UnsafeUtility.Free(m_State, Allocator.Persistent);
            m_State = null;
        }
    }
}
