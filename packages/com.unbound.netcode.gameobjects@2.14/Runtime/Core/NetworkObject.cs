using System;
using System.Collections.Generic;
using Unity.Netcode.Components;
using UnityEngine;

namespace Unity.Netcode
{
    [AddComponentMenu("Netcode/Network Object", -99)]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@latest/?subfolder=/manual/components/core/networkobject.html")]
    public sealed class NetworkObject : MonoBehaviour
    {
        public delegate bool VisibilityDelegate(ulong clientId);
        public delegate bool SpawnDelegate(ulong clientId);
        public delegate bool OnDeferedDespawnCompleteDelegateHandler();
        public delegate void OnOwnershipPermissionsFailureDelegateHandler(OwnershipPermissionsFailureStatus changeOwnershipFailure);
        public delegate void OnOwnershipRequestResponseDelegateHandler(OwnershipRequestResponseStatus ownershipRequestResponse);
        public delegate bool OnOwnershipRequestedDelegateHandler(ulong clientRequesting);

        [Flags]
        public enum OwnershipStatus
        {
            None = 0,
            Distributable = 1,
            Transferable = 2,
            RequestRequired = 4,
            SessionOwner = 8,
            All = -1,
        }

        public enum OwnershipLockActions
        {
            None = 0,
            SetAndLock = 1,
            SetAndUnlock = 2,
        }

        public enum OwnershipPermissionsFailureStatus
        {
            Locked = 0,
            RequestRequired = 1,
            RequestInProgress = 2,
            NotTransferrable = 3,
            SessionOwnerOnly = 4,
        }

        public enum OwnershipRequestResponseStatus
        {
            Approved = 0,
            Locked = 1,
            RequestInProgress = 2,
            CannotRequest = 3,
            Denied = 4,
        }

        public enum OwnershipRequestStatus
        {
            RequestSent = 0,
            AlreadyOwner = 1,
            RequestRequiredNotSet = 2,
            Locked = 3,
            RequestInProgress = 4,
            SessionOwnerOnly = 5,
            InvalidOperation = 6,
        }

        [SerializeField] internal uint GlobalObjectIdHash;
        [SerializeField] internal uint InScenePlacedSourceGlobalObjectIdHash;
        [SerializeField] internal bool m_InScenePlacedDisabledByDefault;
        [SerializeField] public int DeferredDespawnTick;
        [SerializeField] internal OwnershipStatus Ownership = OwnershipStatus.Distributable;
        [SerializeField] public bool AlwaysReplicateAsRoot;
        [SerializeField] public bool SynchronizeTransform = true;
        [SerializeField] internal bool m_InScenePlaced;
        [SerializeField] public bool ActiveSceneSynchronization;
        [SerializeField] public bool SceneMigrationSynchronization = true;
        [SerializeField] public bool SpawnWithObservers = true;
        [SerializeField] public bool DontDestroyWithOwner;
        [SerializeField] public bool AutoObjectParentSync = true;
        [SerializeField] public bool SyncOwnerTransformWhenParented = true;
        [SerializeField] public bool AllowOwnerToParent;

        [NonSerialized] public VisibilityDelegate CheckObjectVisibility;
        [NonSerialized] public SpawnDelegate IncludeTransformWhenSpawning;
        [NonSerialized] public OnDeferedDespawnCompleteDelegateHandler OnDeferredDespawnComplete;
        [NonSerialized] public Action OnMigratedToNewScene;
        [NonSerialized] public OnOwnershipPermissionsFailureDelegateHandler OnOwnershipPermissionsFailure;
        [NonSerialized] public OnOwnershipRequestResponseDelegateHandler OnOwnershipRequestResponse;
        [NonSerialized] public OnOwnershipRequestedDelegateHandler OnOwnershipRequested;

        internal NetworkManager m_NetworkManager;
        internal ulong m_NetworkObjectId;
        internal ulong m_OwnerClientId;
        internal bool m_IsSpawned;
        internal bool m_IsPlayerObject;
        internal bool? m_IsSceneObject;
        internal bool m_IsOwnershipLocked;
        internal bool m_IsRequestInProgress;
        internal bool m_WorldPositionStays = true;
        internal NetworkObject m_CurrentParent;
        internal int m_DeferDespawnTargetTick = -1;
        internal bool m_DeferDespawnDestroy = true;

        internal readonly HashSet<ulong> Observers = new HashSet<ulong>();
        internal readonly List<NetworkBehaviour> ChildNetworkBehaviours = new List<NetworkBehaviour>(4);
        private readonly List<NetworkTransform> m_NetworkTransforms = new List<NetworkTransform>(2);
        private readonly List<NetworkRigidbodyBase> m_NetworkRigidbodies = new List<NetworkRigidbodyBase>(2);

        public NetworkManager NetworkManager => m_NetworkManager ?? NetworkManager.Singleton;
        public ulong NetworkObjectId => m_NetworkObjectId;
        public ulong OwnerClientId => m_OwnerClientId;
        public uint PrefabIdHash => GlobalObjectIdHash;
        public bool IsSpawned => m_IsSpawned;
        public bool IsPlayerObject => m_IsPlayerObject;
        public bool DestroyWithScene { get; set; }
        public bool InScenePlaced => m_InScenePlaced;
        public bool? IsSceneObject => m_IsSceneObject;
        public NetworkObject CurrentParent => m_CurrentParent;
        public bool IsOwner => NetworkManager != null && m_OwnerClientId == NetworkManager.LocalClientId;
        public bool IsOwnedByServer => m_OwnerClientId == NetworkManager.ServerClientId;
        public bool IsLocalPlayer => m_IsPlayerObject && IsOwner;
        public bool HasAuthority => NetworkManager != null && (NetworkManager.DistributedAuthorityMode ? IsOwner : NetworkManager.IsServer);
        public bool IsOwnershipDistributable => (Ownership & OwnershipStatus.Distributable) != 0;
        public bool IsOwnershipTransferable => (Ownership & OwnershipStatus.Transferable) != 0;
        public bool IsOwnershipRequestRequired => (Ownership & OwnershipStatus.RequestRequired) != 0;
        public bool IsOwnershipSessionOwner => (Ownership & OwnershipStatus.SessionOwner) != 0;
        public bool IsOwnershipLocked => m_IsOwnershipLocked;
        public bool IsRequestInProgress => m_IsRequestInProgress;
        public List<NetworkTransform> NetworkTransforms => m_NetworkTransforms;
        public List<NetworkRigidbodyBase> NetworkRigidbodies => m_NetworkRigidbodies;

        public NetworkObject() { }

        internal void RefreshChildBehaviours()
        {
            ChildNetworkBehaviours.Clear();
            m_NetworkTransforms.Clear();
            m_NetworkRigidbodies.Clear();

            var all = GetComponentsInChildren<NetworkBehaviour>(true);
            ushort idx = 0;
            for (int i = 0; i < all.Length; i++)
            {
                var nb = all[i];
                if (nb == null) continue;
                // Only include behaviours belonging to this NetworkObject (not nested child NetworkObjects)
                var owningNo = nb.GetComponentInParent<NetworkObject>();
                if (owningNo != this) continue;
                nb.m_NetworkObject = this;
                nb.m_NetworkBehaviourId = idx++;
                ChildNetworkBehaviours.Add(nb);
                if (nb is NetworkTransform nt) m_NetworkTransforms.Add(nt);
                if (nb is NetworkRigidbodyBase nrb) m_NetworkRigidbodies.Add(nrb);
            }
        }

        public NetworkBehaviour GetNetworkBehaviourAtOrderIndex(ushort index)
        {
            if (ChildNetworkBehaviours.Count == 0) RefreshChildBehaviours();
            return index < ChildNetworkBehaviours.Count ? ChildNetworkBehaviours[index] : null;
        }

        public ushort GetNetworkBehaviourOrderIndex(NetworkBehaviour instance)
        {
            if (ChildNetworkBehaviours.Count == 0) RefreshChildBehaviours();
            for (ushort i = 0; i < ChildNetworkBehaviours.Count; i++)
            {
                if (ChildNetworkBehaviours[i] == instance) return i;
            }
            return ushort.MaxValue;
        }

        public void Spawn(bool destroyWithScene = false)
        {
            SpawnInternal(NetworkManager.ServerClientId, destroyWithScene, isPlayerObject: false);
        }

        public void SpawnWithOwnership(ulong clientId, bool destroyWithScene = false)
        {
            SpawnInternal(clientId, destroyWithScene, isPlayerObject: false);
        }

        public void SpawnAsPlayerObject(ulong clientId, bool destroyWithScene = false)
        {
            SpawnInternal(clientId, destroyWithScene, isPlayerObject: true);
        }

        internal void SpawnInternal(ulong ownerClientId, bool destroyWithScene, bool isPlayerObject)
        {
            var nm = m_NetworkManager ?? NetworkManager.Singleton;
            if (nm == null || !nm.IsListening)
            {
                throw new NotListeningException("Cannot spawn NetworkObject when NetworkManager is not listening.");
            }
            if (!nm.IsServer && !nm.DistributedAuthorityMode)
            {
                throw new NotServerException("Only the server can spawn NetworkObjects in ClientServer mode.");
            }
            if (m_IsSpawned)
            {
                throw new SpawnStateException($"NetworkObject {name} (Id={m_NetworkObjectId}) is already spawned.");
            }

            m_NetworkManager = nm;
            DestroyWithScene = destroyWithScene;
            nm.SpawnManager.SpawnNetworkObjectLocally(this, 0UL, isSceneObject: m_IsSceneObject ?? m_InScenePlaced, isPlayerObject: isPlayerObject, ownerClientId: ownerClientId, readPayload: false, reader: default);
            nm.ReplicateObjectSpawnToObservers(this);
        }

        public void Despawn(bool destroy = true)
        {
            var nm = m_NetworkManager ?? NetworkManager.Singleton;
            if (!m_IsSpawned || nm == null) return;
            if (!nm.IsServer && !nm.DistributedAuthorityMode)
            {
                throw new NotServerException("Only the server can despawn NetworkObjects.");
            }

            nm.BroadcastObjectDespawn(this, destroy);
            nm.SpawnManager.DespawnObjectLocally(this, destroy);
        }

        public void DeferDespawn(int tickOffset, bool destroy = true)
        {
            if (!m_IsSpawned || NetworkManager == null) return;
            int currentTick = NetworkManager.LocalTime.Tick;
            m_DeferDespawnTargetTick = currentTick + Math.Max(1, tickOffset);
            m_DeferDespawnDestroy = destroy;
            DeferredDespawnTick = m_DeferDespawnTargetTick;
            for (int i = 0; i < ChildNetworkBehaviours.Count; i++)
            {
                ChildNetworkBehaviours[i]?.OnDeferringDespawn(m_DeferDespawnTargetTick);
            }
            NetworkManager.RegisterDeferredDespawn(this);
        }

        public void ChangeOwnership(ulong newOwnerClientId)
        {
            var nm = NetworkManager;
            if (nm == null || !nm.IsListening || !m_IsSpawned) return;
            if (!nm.IsServer && !nm.DistributedAuthorityMode)
            {
                throw new NotServerException("Only the server can change ownership in ClientServer mode.");
            }

            ulong previousOwner = m_OwnerClientId;
            if (previousOwner == newOwnerClientId) return;

            nm.FlushDirtyNetworkVariables();
            ApplyOwnershipChangeLocally(previousOwner, newOwnerClientId);
            nm.BroadcastOwnershipChange(this, newOwnerClientId);
            nm.SendOwnerReadableVariablesToClient(this, newOwnerClientId);
        }

        public void RemoveOwnership()
        {
            ChangeOwnership(NetworkManager.ServerClientId);
        }

        internal void ApplyOwnershipChangeLocally(ulong previousOwner, ulong newOwner)
        {
            var nm = NetworkManager;
            bool wasLocalOwner = nm != null && previousOwner == nm.LocalClientId;
            bool isNowLocalOwner = nm != null && newOwner == nm.LocalClientId;

            m_OwnerClientId = newOwner;
            nm?.SpawnManager?.UpdateOwnershipTable(this, previousOwner, newOwner);

            for (int i = 0; i < ChildNetworkBehaviours.Count; i++)
            {
                var nb = ChildNetworkBehaviours[i];
                if (nb == null) continue;
                if (wasLocalOwner && !isNowLocalOwner)
                {
                    nb.OnLostOwnership();
                }
                else if (!wasLocalOwner && isNowLocalOwner)
                {
                    nb.OnGainedOwnership();
                }
                nb.InvokeOnOwnershipChanged(previousOwner, newOwner);
            }
        }

        public bool IsNetworkVisibleTo(ulong clientId)
        {
            return Observers.Contains(clientId);
        }

        public HashSet<ulong>.Enumerator GetObservers()
        {
            return Observers.GetEnumerator();
        }

        public void NetworkShow(ulong clientId)
        {
            var nm = NetworkManager;
            if (nm == null || !nm.IsServer)
            {
                throw new NotServerException("Only the server can call NetworkShow.");
            }
            if (!m_IsSpawned)
            {
                throw new SpawnStateException("Cannot call NetworkShow on an unspawned NetworkObject.");
            }
            if (!Observers.Contains(clientId))
            {
                // Flush pending deltas to existing observers BEFORE adding the newly revealed observer
                // so the new observer receives full state via WriteField and never gets duplicate deltas.
                nm.FlushDirtyNetworkVariables();
                Observers.Add(clientId);
                if (clientId != nm.LocalClientId)
                {
                    nm.SendCreateObjectToClient(this, clientId);
                }
            }
        }

        public static void NetworkShow(List<NetworkObject> networkObjects, ulong clientId)
        {
            if (networkObjects == null) return;
            for (int i = 0; i < networkObjects.Count; i++)
            {
                networkObjects[i]?.NetworkShow(clientId);
            }
        }

        public void NetworkHide(ulong clientId)
        {
            var nm = NetworkManager;
            if (nm == null || !nm.IsServer)
            {
                throw new NotServerException("Only the server can call NetworkHide.");
            }
            if (!m_IsSpawned)
            {
                throw new SpawnStateException("Cannot call NetworkHide on an unspawned NetworkObject.");
            }
            if (clientId == nm.LocalClientId && nm.IsHost)
            {
                throw new VisibilityChangeException("Cannot hide a NetworkObject from the Host.");
            }
            if (Observers.Remove(clientId))
            {
                nm.SendDestroyObjectToClient(m_NetworkObjectId, true, clientId);
            }
        }

        public static void NetworkHide(List<NetworkObject> networkObjects, ulong clientId)
        {
            if (networkObjects == null) return;
            for (int i = 0; i < networkObjects.Count; i++)
            {
                networkObjects[i]?.NetworkHide(clientId);
            }
        }

        public bool TrySetParent(NetworkObject parent, bool worldPositionStays = true)
        {
            return TrySetParentInternal(parent != null ? parent.transform : null, parent, worldPositionStays);
        }

        public bool TrySetParent(GameObject parent, bool worldPositionStays = true)
        {
            return TrySetParentInternal(parent != null ? parent.transform : null, parent != null ? parent.GetComponent<NetworkObject>() : null, worldPositionStays);
        }

        public bool TrySetParent(Transform parent, bool worldPositionStays = true)
        {
            return TrySetParentInternal(parent, parent != null ? parent.GetComponent<NetworkObject>() : null, worldPositionStays);
        }

        public bool TryRemoveParent(bool worldPositionStays = true)
        {
            return TrySetParentInternal(null, null, worldPositionStays);
        }

        private bool TrySetParentInternal(Transform parentTransform, NetworkObject parentNetObj, bool worldPositionStays)
        {
            var nm = NetworkManager;
            if (!m_IsSpawned || nm == null || !nm.IsListening)
            {
                return false;
            }

            bool hasPerm = nm.IsServer || (AllowOwnerToParent && IsOwner);
            if (!hasPerm)
            {
                // 2.14.0 contract: rejected parenting leaves parent, position, rotation, and scale untouched
                return false;
            }

            if (parentTransform != null && parentNetObj == null)
            {
                return false;
            }
            if (parentNetObj != null && !parentNetObj.IsSpawned)
            {
                return false;
            }

            Transform prevParent = transform.parent;
            Vector3 prevLocalPos = transform.localPosition;
            Quaternion prevLocalRot = transform.localRotation;
            Vector3 prevLocalScale = transform.localScale;

            try
            {
                m_WorldPositionStays = worldPositionStays;
                transform.SetParent(parentTransform, worldPositionStays);
                m_CurrentParent = parentNetObj;
                NotifyParentChanged(parentNetObj);

                if (AutoObjectParentSync)
                {
                    nm.BroadcastParentSync(this, parentNetObj, worldPositionStays);
                }
                return true;
            }
            catch
            {
                // Restore original transform state cleanly on failure
                transform.SetParent(prevParent, false);
                transform.localPosition = prevLocalPos;
                transform.localRotation = prevLocalRot;
                transform.localScale = prevLocalScale;
                return false;
            }
        }

        internal void ApplyRemoteParentSync(NetworkObject parentNetObj, bool worldPositionStays, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            m_WorldPositionStays = worldPositionStays;
            transform.SetParent(parentNetObj != null ? parentNetObj.transform : null, worldPositionStays);
            if (worldPositionStays)
            {
                transform.position = pos;
                transform.rotation = rot;
            }
            else
            {
                transform.localPosition = pos;
                transform.localRotation = rot;
            }
            transform.localScale = scale;
            m_CurrentParent = parentNetObj;
            NotifyParentChanged(parentNetObj);
        }

        private void NotifyParentChanged(NetworkObject parentNetObj)
        {
            for (int i = 0; i < ChildNetworkBehaviours.Count; i++)
            {
                ChildNetworkBehaviours[i]?.OnNetworkObjectParentChanged(parentNetObj);
            }
        }

        public bool WorldPositionStays() => m_WorldPositionStays;

        public void SetSceneObjectStatus(bool isSceneObject = false)
        {
            m_IsSceneObject = isSceneObject;
        }

        public bool HasOwnershipStatus(OwnershipStatus status) => (Ownership & status) == status;

        public bool SetOwnershipStatus(OwnershipStatus status, bool clearAndSet = false, OwnershipLockActions lockAction = OwnershipLockActions.None)
        {
            if (clearAndSet) Ownership = status;
            else Ownership |= status;
            if (lockAction == OwnershipLockActions.SetAndLock) m_IsOwnershipLocked = true;
            else if (lockAction == OwnershipLockActions.SetAndUnlock) m_IsOwnershipLocked = false;
            return true;
        }

        public bool RemoveOwnershipStatus(OwnershipStatus status)
        {
            Ownership &= ~status;
            return true;
        }

        public bool SetOwnershipLock(bool lockOwnership = true)
        {
            m_IsOwnershipLocked = lockOwnership;
            return true;
        }

        public OwnershipRequestStatus RequestOwnership()
        {
            if (IsOwner) return OwnershipRequestStatus.AlreadyOwner;
            if (m_IsOwnershipLocked) return OwnershipRequestStatus.Locked;
            if (m_IsRequestInProgress) return OwnershipRequestStatus.RequestInProgress;
            if (!IsOwnershipRequestRequired) return OwnershipRequestStatus.RequestRequiredNotSet;
            return OwnershipRequestStatus.RequestSent;
        }

        public NetworkObject InstantiateAndSpawn(
            NetworkManager networkManager,
            ulong ownerClientId = 0,
            bool destroyWithScene = false,
            bool isPlayerObject = false,
            bool forceOverride = false,
            Vector3 position = default,
            Quaternion rotation = default)
        {
            if (networkManager == null || networkManager.SpawnManager == null)
            {
                throw new NotListeningException("NetworkManager is null or not initialized.");
            }
            return networkManager.SpawnManager.InstantiateAndSpawn(this, ownerClientId, destroyWithScene, isPlayerObject, forceOverride, position, rotation);
        }

        public static NetworkObject InstantiateAndSpawn(
            GameObject networkPrefab,
            NetworkManager networkManager,
            ulong ownerClientId = 0,
            bool destroyWithScene = false,
            bool isPlayerObject = false,
            bool forceOverride = false,
            Vector3 position = default,
            Quaternion rotation = default)
        {
            if (networkPrefab == null || !networkPrefab.TryGetComponent<NetworkObject>(out var no))
            {
                throw new ArgumentException("Prefab does not have a NetworkObject component.", nameof(networkPrefab));
            }
            return no.InstantiateAndSpawn(networkManager, ownerClientId, destroyWithScene, isPlayerObject, forceOverride, position, rotation);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (!Application.isPlaying && GlobalObjectIdHash == 0u)
            {
                var gid = UnityEditor.GlobalObjectId.GetGlobalObjectIdSlow(this);
                string s = gid.ToString();
                if (!string.IsNullOrEmpty(s))
                {
                    GlobalObjectIdHash = NetcodeHashing.Hash32(s);
                }
            }
        }
#endif
    }
}
