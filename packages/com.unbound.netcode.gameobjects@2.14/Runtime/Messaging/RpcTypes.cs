using System;
using System.Collections.Generic;
using Unity.Collections;

namespace Unity.Netcode
{
    public enum SendTo
    {
        Owner = 0,
        NotOwner = 1,
        Server = 2,
        NotServer = 3,
        Me = 4,
        NotMe = 5,
        Everyone = 6,
        ClientsAndHost = 7,
        Authority = 8,
        NotAuthority = 9,
        SpecifiedInParams = 10,
    }

    public enum RpcDelivery
    {
        Reliable = 0,
        Unreliable = 1,
    }

    public enum RpcInvokePermission
    {
        Everyone = 0,
        Server = 1,
        Owner = 2,
    }

    public enum LocalDeferMode
    {
        Default = 0,
        Defer = 1,
        SendImmediate = 2,
    }

    public enum RpcTargetUse
    {
        Temp = 0,
        Persistent = 1,
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class RpcAttribute : Attribute
    {
        public struct RpcAttributeParams
        {
            public bool AllowTargetOverride;
            public bool DeferLocal;
            public RpcDelivery Delivery;
            public RpcInvokePermission InvokePermission;
            public bool RequireOwnership;
        }

        public SendTo Target { get; }
        public bool AllowTargetOverride;
        public bool DeferLocal;
        public RpcDelivery Delivery = RpcDelivery.Reliable;
        public RpcInvokePermission InvokePermission = RpcInvokePermission.Everyone;
        public bool RequireOwnership;

        public RpcAttribute(SendTo target)
        {
            Target = target;
        }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class ServerRpcAttribute : RpcAttribute
    {
        public new bool RequireOwnership = true;

        public ServerRpcAttribute() : base(SendTo.Server)
        {
            InvokePermission = RpcInvokePermission.Owner;
        }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class ClientRpcAttribute : RpcAttribute
    {
        public ClientRpcAttribute() : base(SendTo.ClientsAndHost)
        {
            InvokePermission = RpcInvokePermission.Server;
        }
    }

    public struct RpcReceiveParams
    {
        public ulong SenderClientId;
    }

    public struct RpcSendParams
    {
        public LocalDeferMode LocalDeferMode;
        public BaseRpcTarget Target;

        public static implicit operator RpcSendParams(BaseRpcTarget target) => new RpcSendParams { Target = target };
        public static implicit operator RpcSendParams(LocalDeferMode deferMode) => new RpcSendParams { LocalDeferMode = deferMode };
    }

    public struct RpcParams
    {
        public RpcReceiveParams Receive;
        public RpcSendParams Send;

        public static implicit operator RpcParams(BaseRpcTarget target) => new RpcParams { Send = new RpcSendParams { Target = target } };
        public static implicit operator RpcParams(LocalDeferMode deferMode) => new RpcParams { Send = new RpcSendParams { LocalDeferMode = deferMode } };
        public static implicit operator RpcParams(RpcReceiveParams receive) => new RpcParams { Receive = receive };
        public static implicit operator RpcParams(RpcSendParams send) => new RpcParams { Send = send };
    }

    public struct ServerRpcReceiveParams
    {
        public ulong SenderClientId;
    }

    public struct ServerRpcSendParams
    {
    }

    public struct ServerRpcParams
    {
        public ServerRpcReceiveParams Receive;
        public ServerRpcSendParams Send;
    }

    public struct ClientRpcReceiveParams
    {
    }

    public struct ClientRpcSendParams
    {
        public IReadOnlyList<ulong> TargetClientIds;
        public NativeArray<ulong>? TargetClientIdsNativeArray;
    }

    public struct ClientRpcParams
    {
        public ClientRpcReceiveParams Receive;
        public ClientRpcSendParams Send;
    }

    public abstract class BaseRpcTarget : IDisposable
    {
        protected NetworkManager m_NetworkManager;
        internal bool IsLocked;
        internal RpcTargetUse UseMode = RpcTargetUse.Persistent;
        internal bool IsDisposed;

        internal BaseRpcTarget(NetworkManager manager)
        {
            m_NetworkManager = manager;
        }

        protected void CheckLockBeforeDispose()
        {
            if (IsLocked)
            {
                throw new InvalidOperationException("Cannot dispose a locked built-in RpcTarget.");
            }
        }

        internal abstract void ResolveTargets(NetworkObject netObj, ulong senderClientId, List<ulong> outTargets);

        internal void DisposeIfTemp()
        {
            if (UseMode == RpcTargetUse.Temp && !IsLocked && !IsDisposed)
            {
                Dispose();
            }
        }

        public abstract void Dispose();
    }

    internal sealed class BuiltinSendToRpcTarget : BaseRpcTarget
    {
        internal readonly SendTo Mode;

        public BuiltinSendToRpcTarget(NetworkManager manager, SendTo mode) : base(manager)
        {
            Mode = mode;
            IsLocked = true;
            UseMode = RpcTargetUse.Persistent;
        }

        internal override void ResolveTargets(NetworkObject netObj, ulong senderClientId, List<ulong> outTargets)
        {
            RpcTarget.ResolveSendTo(m_NetworkManager, netObj, senderClientId, Mode, outTargets);
        }

        public override void Dispose()
        {
            CheckLockBeforeDispose();
            IsDisposed = true;
        }
    }

    internal sealed class SingleRpcTarget : BaseRpcTarget
    {
        internal ulong ClientId;

        public SingleRpcTarget(NetworkManager manager, ulong clientId, RpcTargetUse use) : base(manager)
        {
            ClientId = clientId;
            UseMode = use;
        }

        internal override void ResolveTargets(NetworkObject netObj, ulong senderClientId, List<ulong> outTargets)
        {
            outTargets.Add(ClientId);
        }

        public override void Dispose()
        {
            CheckLockBeforeDispose();
            IsDisposed = true;
        }
    }

    internal sealed class GroupRpcTarget : BaseRpcTarget
    {
        internal readonly List<ulong> ClientIds = new List<ulong>(8);
        internal bool Exclude;

        public GroupRpcTarget(NetworkManager manager, bool exclude, RpcTargetUse use) : base(manager)
        {
            Exclude = exclude;
            UseMode = use;
        }

        internal override void ResolveTargets(NetworkObject netObj, ulong senderClientId, List<ulong> outTargets)
        {
            if (!Exclude)
            {
                for (int i = 0; i < ClientIds.Count; i++)
                {
                    outTargets.Add(ClientIds[i]);
                }
            }
            else if (m_NetworkManager != null)
            {
                var all = m_NetworkManager.ConnectedClientsIds;
                for (int i = 0; i < all.Count; i++)
                {
                    ulong id = all[i];
                    if (!ClientIds.Contains(id))
                    {
                        outTargets.Add(id);
                    }
                }
            }
        }

        public override void Dispose()
        {
            CheckLockBeforeDispose();
            ClientIds.Clear();
            IsDisposed = true;
        }
    }

    public class RpcTarget
    {
        private readonly NetworkManager m_Manager;

        public BaseRpcTarget Authority;
        public BaseRpcTarget ClientsAndHost;
        public BaseRpcTarget Everyone;
        public BaseRpcTarget Me;
        public BaseRpcTarget NotAuthority;
        public BaseRpcTarget NotMe;
        public BaseRpcTarget NotOwner;
        public BaseRpcTarget NotServer;
        public BaseRpcTarget Owner;
        public BaseRpcTarget Server;

        internal RpcTarget(NetworkManager manager)
        {
            m_Manager = manager;
            Authority = new BuiltinSendToRpcTarget(manager, SendTo.Authority);
            ClientsAndHost = new BuiltinSendToRpcTarget(manager, SendTo.ClientsAndHost);
            Everyone = new BuiltinSendToRpcTarget(manager, SendTo.Everyone);
            Me = new BuiltinSendToRpcTarget(manager, SendTo.Me);
            NotAuthority = new BuiltinSendToRpcTarget(manager, SendTo.NotAuthority);
            NotMe = new BuiltinSendToRpcTarget(manager, SendTo.NotMe);
            NotOwner = new BuiltinSendToRpcTarget(manager, SendTo.NotOwner);
            NotServer = new BuiltinSendToRpcTarget(manager, SendTo.NotServer);
            Owner = new BuiltinSendToRpcTarget(manager, SendTo.Owner);
            Server = new BuiltinSendToRpcTarget(manager, SendTo.Server);
        }

        public void Dispose()
        {
        }

        public BaseRpcTarget Single(ulong clientId, RpcTargetUse use)
        {
            return new SingleRpcTarget(m_Manager, clientId, use);
        }

        public BaseRpcTarget Group(ulong[] clientIds, RpcTargetUse use)
        {
            var t = new GroupRpcTarget(m_Manager, false, use);
            if (clientIds != null)
            {
                for (int i = 0; i < clientIds.Length; i++) t.ClientIds.Add(clientIds[i]);
            }
            return t;
        }

        public BaseRpcTarget Group(NativeArray<ulong> clientIds, RpcTargetUse use)
        {
            var t = new GroupRpcTarget(m_Manager, false, use);
            if (clientIds.IsCreated)
            {
                for (int i = 0; i < clientIds.Length; i++) t.ClientIds.Add(clientIds[i]);
            }
            return t;
        }

        public BaseRpcTarget Group(NativeList<ulong> clientIds, RpcTargetUse use)
        {
            var t = new GroupRpcTarget(m_Manager, false, use);
            if (clientIds.IsCreated)
            {
                for (int i = 0; i < clientIds.Length; i++) t.ClientIds.Add(clientIds[i]);
            }
            return t;
        }

        public BaseRpcTarget Group<T>(T clientIds, RpcTargetUse use) where T : IEnumerable<ulong>
        {
            var t = new GroupRpcTarget(m_Manager, false, use);
            if (clientIds != null)
            {
                foreach (var id in clientIds) t.ClientIds.Add(id);
            }
            return t;
        }

        public BaseRpcTarget Not(ulong excludedClientId, RpcTargetUse use)
        {
            var t = new GroupRpcTarget(m_Manager, true, use);
            t.ClientIds.Add(excludedClientId);
            return t;
        }

        public BaseRpcTarget Not(ulong[] excludedClientIds, RpcTargetUse use)
        {
            var t = new GroupRpcTarget(m_Manager, true, use);
            if (excludedClientIds != null)
            {
                for (int i = 0; i < excludedClientIds.Length; i++) t.ClientIds.Add(excludedClientIds[i]);
            }
            return t;
        }

        public BaseRpcTarget Not(NativeArray<ulong> excludedClientIds, RpcTargetUse use)
        {
            var t = new GroupRpcTarget(m_Manager, true, use);
            if (excludedClientIds.IsCreated)
            {
                for (int i = 0; i < excludedClientIds.Length; i++) t.ClientIds.Add(excludedClientIds[i]);
            }
            return t;
        }

        public BaseRpcTarget Not(NativeList<ulong> excludedClientIds, RpcTargetUse use)
        {
            var t = new GroupRpcTarget(m_Manager, true, use);
            if (excludedClientIds.IsCreated)
            {
                for (int i = 0; i < excludedClientIds.Length; i++) t.ClientIds.Add(excludedClientIds[i]);
            }
            return t;
        }

        public BaseRpcTarget Not<T>(T excludedClientIds, RpcTargetUse use) where T : IEnumerable<ulong>
        {
            var t = new GroupRpcTarget(m_Manager, true, use);
            if (excludedClientIds != null)
            {
                foreach (var id in excludedClientIds) t.ClientIds.Add(id);
            }
            return t;
        }

        internal static void ResolveSendTo(NetworkManager nm, NetworkObject netObj, ulong senderClientId, SendTo mode, List<ulong> outTargets)
        {
            if (nm == null) return;
            var allIds = nm.ConnectedClientsIds;
            ulong ownerId = netObj != null ? netObj.OwnerClientId : NetworkManager.ServerClientId;
            ulong authorityId = nm.DistributedAuthorityMode ? ownerId : NetworkManager.ServerClientId;

            switch (mode)
            {
                case SendTo.Server:
                    outTargets.Add(NetworkManager.ServerClientId);
                    break;
                case SendTo.Owner:
                    outTargets.Add(ownerId);
                    break;
                case SendTo.NotOwner:
                    for (int i = 0; i < allIds.Count; i++)
                    {
                        if (allIds[i] != ownerId) outTargets.Add(allIds[i]);
                    }
                    break;
                case SendTo.NotServer:
                    for (int i = 0; i < allIds.Count; i++)
                    {
                        if (allIds[i] != NetworkManager.ServerClientId) outTargets.Add(allIds[i]);
                    }
                    break;
                case SendTo.Me:
                    outTargets.Add(senderClientId);
                    break;
                case SendTo.NotMe:
                    for (int i = 0; i < allIds.Count; i++)
                    {
                        if (allIds[i] != senderClientId) outTargets.Add(allIds[i]);
                    }
                    break;
                case SendTo.Everyone:
                    if (nm.IsServer && !nm.IsHost)
                    {
                        outTargets.Add(NetworkManager.ServerClientId);
                    }
                    for (int i = 0; i < allIds.Count; i++)
                    {
                        if (!outTargets.Contains(allIds[i])) outTargets.Add(allIds[i]);
                    }
                    break;
                case SendTo.ClientsAndHost:
                    for (int i = 0; i < allIds.Count; i++)
                    {
                        if (allIds[i] == NetworkManager.ServerClientId && !nm.IsHost) continue;
                        outTargets.Add(allIds[i]);
                    }
                    break;
                case SendTo.Authority:
                    outTargets.Add(authorityId);
                    break;
                case SendTo.NotAuthority:
                    for (int i = 0; i < allIds.Count; i++)
                    {
                        if (allIds[i] != authorityId) outTargets.Add(allIds[i]);
                    }
                    break;
            }
        }
    }
}
