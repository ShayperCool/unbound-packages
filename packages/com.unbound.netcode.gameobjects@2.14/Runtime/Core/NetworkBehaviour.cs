using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.Collections;
using UnityEngine;

namespace Unity.Netcode
{
    internal struct __RpcParams
    {
        public ServerRpcParams Server;
        public ClientRpcParams Client;
        public RpcParams Ext;
    }

    public abstract class NetworkBehaviour : MonoBehaviour
    {
        [SerializeField]
        internal bool ShowTopMostFoldoutHeaderGroup = true;

        internal const int __RpcExecStage_Send = 0;
        internal const int __RpcExecStage_Execute = 1;

        internal int __rpc_exec_stage;

        internal NetworkObject m_NetworkObject;
        internal ushort m_NetworkBehaviourId;
        internal readonly List<NetworkVariableBase> NetworkVariableFields = new List<NetworkVariableBase>(4);
        internal bool m_VariablesInitialized;
        internal bool m_IsDirtyQueued;
        internal bool m_IsSpawned;

        internal ulong m_TargetIdBeingSynchronizedValue;
        protected ulong m_TargetIdBeingSynchronized => m_TargetIdBeingSynchronizedValue;

        public NetworkObject NetworkObject
        {
            get
            {
                if (m_NetworkObject == null)
                {
                    m_NetworkObject = GetComponentInParent<NetworkObject>();
                }
                return m_NetworkObject;
            }
        }

        public bool HasNetworkObject => NetworkObject != null;
        public NetworkManager NetworkManager => NetworkObject != null ? NetworkObject.NetworkManager : NetworkManager.Singleton;
        public ulong NetworkObjectId => NetworkObject != null ? NetworkObject.NetworkObjectId : 0UL;
        public ushort NetworkBehaviourId => m_NetworkBehaviourId;
        public ulong OwnerClientId => NetworkObject != null ? NetworkObject.OwnerClientId : NetworkManager.ServerClientId;
        public bool IsSpawned => m_IsSpawned && NetworkObject != null && NetworkObject.IsSpawned;
        public bool IsOwner => NetworkObject != null && NetworkObject.IsOwner;
        public bool IsOwnedByServer => NetworkObject != null && NetworkObject.IsOwnedByServer;
        public bool IsLocalPlayer => NetworkObject != null && NetworkObject.IsLocalPlayer;
        public bool IsServer => NetworkManager != null && NetworkManager.IsServer;
        public bool IsClient => NetworkManager != null && NetworkManager.IsClient;
        public bool IsHost => NetworkManager != null && NetworkManager.IsHost;
        public bool ServerIsHost => NetworkManager != null && NetworkManager.ServerIsHost;
        public bool HasAuthority => NetworkObject != null && NetworkObject.HasAuthority;
        public bool IsSessionOwner => NetworkManager != null && NetworkManager.LocalClient != null && NetworkManager.LocalClient.IsSessionOwner;
        public RpcTarget RpcTarget => NetworkManager != null ? NetworkManager.RpcTarget : null;

        protected NetworkObject GetNetworkObject(ulong networkId)
        {
            var nm = NetworkManager;
            if (nm != null && nm.SpawnManager != null && nm.SpawnManager.SpawnedObjects.TryGetValue(networkId, out var obj))
            {
                return obj;
            }
            return null;
        }

        protected NetworkBehaviour GetNetworkBehaviour(ushort behaviourId)
        {
            return NetworkObject != null ? NetworkObject.GetNetworkBehaviourAtOrderIndex(behaviourId) : null;
        }

        internal virtual void __initializeVariables()
        {
        }

        internal void __addNetworkVariable(NetworkVariableBase v)
        {
            if (v != null)
            {
                NetworkVariableFields.Add(v);
            }
        }

        internal void InitializeVariables()
        {
            if (m_VariablesInitialized) return;
            m_VariablesInitialized = true;
            NetworkVariableFields.Clear();

            __initializeVariables();

            // Reflection fallback only if ILPP did not populate variables (e.g., runtime-only assembly without ILPP)
            if (NetworkVariableFields.Count == 0)
            {
                CollectNetworkVariablesFallback();
            }

            for (int i = 0; i < NetworkVariableFields.Count; i++)
            {
                var v = NetworkVariableFields[i];
                if (v != null)
                {
                    v.Initialize(this);
                }
            }
        }

        private void CollectNetworkVariablesFallback()
        {
            // Collect from base-most NetworkBehaviour subclass down to concrete type in deterministic order
            var hierarchy = new List<Type>(4);
            for (Type t = GetType(); t != null && t != typeof(NetworkBehaviour); t = t.BaseType)
            {
                hierarchy.Add(t);
            }
            for (int h = hierarchy.Count - 1; h >= 0; h--)
            {
                var fields = hierarchy[h].GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                for (int i = 0; i < fields.Length; i++)
                {
                    var fi = fields[i];
                    if (typeof(NetworkVariableBase).IsAssignableFrom(fi.FieldType))
                    {
                        var val = fi.GetValue(this) as NetworkVariableBase;
                        if (val != null)
                        {
                            val.m_Name = fi.Name;
                            NetworkVariableFields.Add(val);
                        }
                    }
                }
            }
        }

        internal void MarkVariablesDirty()
        {
            if (!m_IsSpawned || m_IsDirtyQueued) return;
            var nm = NetworkManager;
            if (nm != null && nm.IsListening)
            {
                m_IsDirtyQueued = true;
                nm.EnqueueDirtyBehaviour(this);
            }
        }

        internal void WriteNetworkVariablesFull(FastBufferWriter writer, ulong targetClientId)
        {
            InitializeVariables();
            int count = NetworkVariableFields.Count;
            writer.WriteUnmanagedSafe(in count);
            for (int i = 0; i < count; i++)
            {
                var v = NetworkVariableFields[i];
                bool canRead = v != null && v.CanClientRead(targetClientId);
                writer.WriteByteSafe(canRead ? (byte)1 : (byte)0);
                if (canRead)
                {
                    v.WriteField(writer);
                }
            }
        }

        internal void ReadNetworkVariablesFull(FastBufferReader reader)
        {
            InitializeVariables();
            reader.ReadUnmanagedSafe(out int count);
            int limit = Math.Min(count, NetworkVariableFields.Count);
            for (int i = 0; i < limit; i++)
            {
                reader.ReadByteSafe(out byte hasValue);
                var v = NetworkVariableFields[i];
                if (hasValue != 0 && v != null)
                {
                    v.ReadField(reader);
                }
            }
        }

        internal void ResetAllVariableDirtyStates()
        {
            for (int i = 0; i < NetworkVariableFields.Count; i++)
            {
                NetworkVariableFields[i]?.ResetDirty();
            }
            m_IsDirtyQueued = false;
        }

        internal void InvokeOnNetworkPreSpawn(ref NetworkManager networkManager) => OnNetworkPreSpawn(ref networkManager);
        internal void InvokeOnNetworkPostSpawn()
        {
            InternalOnNetworkPostSpawn();
            OnNetworkPostSpawn();
        }
        internal void InvokeOnNetworkSessionSynchronized()
        {
            InternalOnNetworkSessionSynchronized();
            OnNetworkSessionSynchronized();
        }
        internal void InvokeOnOwnershipChanged(ulong previous, ulong current) => OnOwnershipChanged(previous, current);

        internal void WriteSynchronizePayload(FastBufferWriter writer, ulong targetClientId)
        {
            m_TargetIdBeingSynchronizedValue = targetClientId;
            try
            {
                var bw = new BufferSerializerWriter(writer);
                var ser = new BufferSerializer<BufferSerializerWriter>(ref bw);
                OnSynchronize(ref ser);
            }
            finally
            {
                m_TargetIdBeingSynchronizedValue = 0UL;
            }
        }

        internal void ReadSynchronizePayload(FastBufferReader reader)
        {
            var br = new BufferSerializerReader(reader);
            var ser = new BufferSerializer<BufferSerializerReader>(ref br);
            OnSynchronize(ref ser);
        }

        // ---- Lifecycle callbacks ----

        protected virtual void OnNetworkPreSpawn(ref NetworkManager networkManager) { }
        public virtual void OnNetworkSpawn() { }
        protected internal virtual void InternalOnNetworkPostSpawn() { }
        protected virtual void OnNetworkPostSpawn() { }
        protected internal virtual void InternalOnNetworkSessionSynchronized() { }
        protected virtual void OnNetworkSessionSynchronized() { }
        protected virtual void OnInSceneObjectsSpawned() { }
        public virtual void OnNetworkPreDespawn() { }
        public virtual void OnNetworkDespawn() { }
        public virtual void OnDeferringDespawn(int despawnTick) { }
        public virtual void OnGainedOwnership() { }
        public virtual void OnLostOwnership() { }
        protected virtual void OnOwnershipChanged(ulong previous, ulong current) { }
        public virtual void OnNetworkObjectParentChanged(NetworkObject parentNetworkObject) { }
        public virtual void OnReanticipate(double lastRoundTripTime) { }
        protected virtual void OnSynchronize<T>(ref BufferSerializer<T> serializer) where T : IReaderWriter { }
        protected internal virtual void OnIsDestroying() { }

        public virtual void OnDestroy()
        {
            OnIsDestroying();
            for (int i = 0; i < NetworkVariableFields.Count; i++)
            {
                NetworkVariableFields[i]?.Dispose();
            }
            NetworkVariableFields.Clear();
        }

        // ---- Internal RPC bridges (made public at ILPP time by RuntimeAccessModifiersILPP) ----

        internal bool __rpc_check_can_send_unified(uint rpcId, SendTo target, RpcInvokePermission invokePermission, bool allowTargetOverride, ref RpcParams rpcParams)
        {
            var nm = NetworkManager;
            if (nm == null || !nm.IsListening)
            {
                NetworkLog.LogWarning($"Cannot send RPC ({rpcId}) while NetworkManager is not listening.");
                return false;
            }
            if (!IsSpawned)
            {
                NetworkLog.LogWarning($"Cannot send RPC ({rpcId}) on unspawned NetworkObject.");
                return false;
            }
            if (invokePermission == RpcInvokePermission.Owner && !IsOwner)
            {
                NetworkLog.LogWarning($"Only the owner can invoke RPC ({rpcId}) on {name}.");
                return false;
            }
            if (invokePermission == RpcInvokePermission.Server && !IsServer)
            {
                NetworkLog.LogWarning($"Only the server can invoke RPC ({rpcId}) on {name}.");
                return false;
            }
            return true;
        }

        internal bool __rpc_check_can_send_server(uint rpcId, bool requireOwnership)
        {
            var nm = NetworkManager;
            if (nm == null || !nm.IsListening)
            {
                NetworkLog.LogWarning($"Cannot send ServerRpc ({rpcId}) while NetworkManager is not listening.");
                return false;
            }
            if (!IsSpawned)
            {
                NetworkLog.LogWarning($"Cannot send ServerRpc ({rpcId}) on unspawned NetworkObject.");
                return false;
            }
            if (requireOwnership && !IsOwner)
            {
                NetworkLog.LogWarning($"Only the owner can invoke ServerRpc ({rpcId}) with RequireOwnership=true on {name}.");
                return false;
            }
            return true;
        }

        internal bool __rpc_check_can_send_client(uint rpcId)
        {
            var nm = NetworkManager;
            if (nm == null || !nm.IsListening)
            {
                NetworkLog.LogWarning($"Cannot send ClientRpc ({rpcId}) while NetworkManager is not listening.");
                return false;
            }
            if (!IsSpawned)
            {
                NetworkLog.LogWarning($"Cannot send ClientRpc ({rpcId}) on unspawned NetworkObject.");
                return false;
            }
            if (!IsServer)
            {
                NetworkLog.LogWarning($"Only the server can invoke ClientRpc ({rpcId}) on {name}.");
                return false;
            }
            return true;
        }

        internal static void __rpc_write_string_array(ref FastBufferWriter writer, string[] value)
        {
            int len = value == null ? -1 : value.Length;
            writer.WriteUnmanagedSafe(in len);
            if (len > 0)
            {
                for (int i = 0; i < len; i++)
                {
                    writer.WriteValueSafe(value[i]);
                }
            }
        }

        internal static void __rpc_read_string_array(ref FastBufferReader reader, out string[] value)
        {
            reader.ReadUnmanagedSafe(out int len);
            if (len < 0)
            {
                value = null;
                return;
            }
            if (len == 0)
            {
                value = Array.Empty<string>();
                return;
            }
            value = new string[len];
            for (int i = 0; i < len; i++)
            {
                reader.ReadValueSafe(out value[i]);
            }
        }

        internal FastBufferWriter __rpc_begin_send(int initialSize)
        {
            return new FastBufferWriter(Math.Max(64, initialSize), Allocator.Temp, 65536);
        }

        internal void __rpc_end_send_unified(
            ref FastBufferWriter writer,
            uint rpcId,
            SendTo target,
            RpcDelivery delivery,
            RpcInvokePermission invokePermission,
            bool deferLocal,
            bool allowTargetOverride,
            RpcParams rpcParams)
        {
            try
            {
                var nm = NetworkManager;
                if (nm == null || !nm.IsListening) return;
                nm.SendUnifiedRpc(this, rpcId, writer, target, delivery, invokePermission, deferLocal, allowTargetOverride, rpcParams);
            }
            finally
            {
                rpcParams.Send.Target?.DisposeIfTemp();
                writer.Dispose();
            }
        }

        internal void __rpc_end_send_server(
            ref FastBufferWriter writer,
            uint rpcId,
            RpcDelivery delivery,
            bool requireOwnership,
            ServerRpcParams rpcParams)
        {
            try
            {
                var nm = NetworkManager;
                if (nm == null || !nm.IsListening) return;
                nm.SendServerRpc(this, rpcId, writer, delivery, requireOwnership, rpcParams);
            }
            finally
            {
                writer.Dispose();
            }
        }

        internal void __rpc_end_send_client(
            ref FastBufferWriter writer,
            uint rpcId,
            RpcDelivery delivery,
            ClientRpcParams rpcParams)
        {
            try
            {
                var nm = NetworkManager;
                if (nm == null || !nm.IsListening) return;
                nm.SendClientRpc(this, rpcId, writer, delivery, rpcParams);
            }
            finally
            {
                writer.Dispose();
            }
        }
    }

    public class NetworkBehaviourUpdater
    {
        public NetworkBehaviourUpdater() { }

        internal void NetworkBehaviourUpdate(NetworkManager networkManager)
        {
            networkManager?.FlushDirtyNetworkVariables();
        }
    }

    public struct NetworkObjectReference : IEquatable<NetworkObjectReference>, INetworkSerializable
    {
        private ulong m_NetworkObjectId;

        public ulong NetworkObjectId => m_NetworkObjectId;

        public NetworkObjectReference(NetworkObject networkObject)
        {
            if (networkObject == null)
            {
                m_NetworkObjectId = 0UL;
                return;
            }
            if (!networkObject.IsSpawned)
            {
                throw new ArgumentException("Cannot create a NetworkObjectReference for an unspawned NetworkObject.", nameof(networkObject));
            }
            m_NetworkObjectId = networkObject.NetworkObjectId;
        }

        public NetworkObjectReference(GameObject gameObject)
            : this(gameObject != null ? gameObject.GetComponent<NetworkObject>() : null)
        {
        }

        public bool TryGet(out NetworkObject networkObject, NetworkManager networkManager = null)
        {
            var nm = networkManager ?? NetworkManager.Singleton;
            if (nm != null && nm.SpawnManager != null && nm.SpawnManager.SpawnedObjects.TryGetValue(m_NetworkObjectId, out networkObject) && networkObject != null)
            {
                return true;
            }
            networkObject = null;
            return false;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref m_NetworkObjectId);
        }

        public bool Equals(NetworkObjectReference other) => m_NetworkObjectId == other.m_NetworkObjectId;
        public override bool Equals(object obj) => obj is NetworkObjectReference other && Equals(other);
        public override int GetHashCode() => m_NetworkObjectId.GetHashCode();

        public static implicit operator NetworkObjectReference(NetworkObject networkObject) => new NetworkObjectReference(networkObject);
        public static implicit operator NetworkObjectReference(GameObject gameObject) => new NetworkObjectReference(gameObject);
        public static implicit operator NetworkObject(NetworkObjectReference networkObjectRef)
        {
            networkObjectRef.TryGet(out var obj);
            return obj;
        }
        public static implicit operator GameObject(NetworkObjectReference networkObjectRef)
        {
            return networkObjectRef.TryGet(out var obj) && obj != null ? obj.gameObject : null;
        }
    }

    public struct NetworkBehaviourReference : IEquatable<NetworkBehaviourReference>, INetworkSerializable
    {
        private ulong m_NetworkObjectId;
        private ushort m_NetworkBehaviourId;

        public NetworkBehaviourReference(NetworkBehaviour networkBehaviour)
        {
            if (networkBehaviour == null || networkBehaviour.NetworkObject == null)
            {
                m_NetworkObjectId = 0UL;
                m_NetworkBehaviourId = 0;
                return;
            }
            m_NetworkObjectId = networkBehaviour.NetworkObjectId;
            m_NetworkBehaviourId = networkBehaviour.NetworkBehaviourId;
        }

        public bool TryGet(out NetworkBehaviour networkBehaviour, NetworkManager networkManager = null)
        {
            var nm = networkManager ?? NetworkManager.Singleton;
            if (nm != null && nm.SpawnManager != null && nm.SpawnManager.SpawnedObjects.TryGetValue(m_NetworkObjectId, out var obj) && obj != null)
            {
                networkBehaviour = obj.GetNetworkBehaviourAtOrderIndex(m_NetworkBehaviourId);
                return networkBehaviour != null;
            }
            networkBehaviour = null;
            return false;
        }

        public bool TryGet<T>(out T networkBehaviour, NetworkManager networkManager = null) where T : NetworkBehaviour
        {
            if (TryGet(out NetworkBehaviour nb, networkManager) && nb is T typed)
            {
                networkBehaviour = typed;
                return true;
            }
            networkBehaviour = null;
            return false;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref m_NetworkObjectId);
            serializer.SerializeValue(ref m_NetworkBehaviourId);
        }

        public bool Equals(NetworkBehaviourReference other)
            => m_NetworkObjectId == other.m_NetworkObjectId && m_NetworkBehaviourId == other.m_NetworkBehaviourId;

        public override bool Equals(object obj) => obj is NetworkBehaviourReference other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(m_NetworkObjectId, m_NetworkBehaviourId);

        public static implicit operator NetworkBehaviourReference(NetworkBehaviour networkBehaviour) => new NetworkBehaviourReference(networkBehaviour);
        public static implicit operator NetworkBehaviour(NetworkBehaviourReference networkBehaviourRef)
        {
            networkBehaviourRef.TryGet(out var nb);
            return nb;
        }
    }
}
