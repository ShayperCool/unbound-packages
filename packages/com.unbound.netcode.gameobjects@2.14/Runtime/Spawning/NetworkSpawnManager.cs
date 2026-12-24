using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.Netcode
{
    [Serializable]
    public class NetworkSpawnManager
    {
        [NonSerialized]
        public readonly Dictionary<ulong, NetworkObject> SpawnedObjects = new Dictionary<ulong, NetworkObject>(64);

        [NonSerialized]
        public readonly HashSet<NetworkObject> SpawnedObjectsList = new HashSet<NetworkObject>();

        [NonSerialized]
        public readonly Dictionary<ulong, Dictionary<ulong, NetworkObject>> OwnershipToObjectsTable = new Dictionary<ulong, Dictionary<ulong, NetworkObject>>(16);

        private readonly List<NetworkObject> m_PlayerObjects = new List<NetworkObject>(8);
        private readonly Queue<(ulong id, float releaseTime)> m_ReleasedNetworkIds = new Queue<(ulong, float)>();
        private ulong m_NextNetworkObjectId = 1UL;

        internal NetworkManager m_NetworkManager;

        public NetworkManager NetworkManager => m_NetworkManager;
        public IReadOnlyList<NetworkObject> PlayerObjects => m_PlayerObjects;

        internal NetworkSpawnManager(NetworkManager networkManager)
        {
            m_NetworkManager = networkManager;
        }

        internal ulong GetNetworkObjectId()
        {
            if (m_NetworkManager != null && m_NetworkManager.NetworkConfig != null && m_NetworkManager.NetworkConfig.RecycleNetworkIds)
            {
                float now = Time.realtimeSinceStartup;
                if (m_ReleasedNetworkIds.Count > 0 && now >= m_ReleasedNetworkIds.Peek().releaseTime)
                {
                    return m_ReleasedNetworkIds.Dequeue().id;
                }
            }
            return m_NextNetworkObjectId++;
        }

        public NetworkObject InstantiateAndSpawn(
            NetworkObject networkPrefab,
            ulong ownerClientId = 0,
            bool destroyWithScene = false,
            bool isPlayerObject = false,
            bool forceOverride = false,
            Vector3 position = default,
            Quaternion rotation = default)
        {
            if (networkPrefab == null)
            {
                throw new ArgumentNullException(nameof(networkPrefab));
            }
            if (m_NetworkManager == null || !m_NetworkManager.IsListening)
            {
                throw new NotListeningException("Cannot InstantiateAndSpawn when NetworkManager is not listening.");
            }
            if (!m_NetworkManager.IsServer && !m_NetworkManager.DistributedAuthorityMode)
            {
                throw new NotServerException("Only the server can InstantiateAndSpawn.");
            }

            if (rotation.x == 0f && rotation.y == 0f && rotation.z == 0f && rotation.w == 0f)
            {
                rotation = Quaternion.identity;
            }

            GameObject prefabGo = networkPrefab.gameObject;
            if (forceOverride && m_NetworkManager.PrefabHandler != null)
            {
                prefabGo = m_NetworkManager.PrefabHandler.GetNetworkPrefabOverride(prefabGo) ?? prefabGo;
            }

            NetworkObject instance;
            if (m_NetworkManager.PrefabHandler != null && m_NetworkManager.PrefabHandler.TryGetHandler(networkPrefab.PrefabIdHash, out var customHandler))
            {
                if (customHandler is INetworkPrefabInstanceHandlerWithData dataHandler
                    && m_NetworkManager.PrefabHandler.TryGetInstantiationData(networkPrefab.PrefabIdHash, out var customData))
                {
                    instance = dataHandler.Instantiate(ownerClientId, position, rotation, customData);
                }
                else
                {
                    instance = customHandler.Instantiate(ownerClientId, position, rotation);
                }
            }
            else
            {
                var go = UnityEngine.Object.Instantiate(prefabGo, position, rotation);
                instance = go.GetComponent<NetworkObject>();
            }

            if (instance == null)
            {
                throw new InvalidOperationException("Instantiated prefab does not contain a NetworkObject component.");
            }

            instance.m_NetworkManager = m_NetworkManager;
            instance.DestroyWithScene = destroyWithScene;
            SpawnNetworkObjectLocally(instance, 0UL, isSceneObject: false, isPlayerObject: isPlayerObject, ownerClientId: ownerClientId, readPayload: false, reader: default);
            m_NetworkManager.ReplicateObjectSpawnToObservers(instance);
            return instance;
        }

        internal NetworkObject CreateLocalNetworkObject(
            uint prefabIdHash,
            ulong ownerClientId,
            Vector3 position,
            Quaternion rotation,
            Vector3 scale,
            bool synchronizeTransform)
        {
            if (m_NetworkManager == null) return null;

            if (m_NetworkManager.PrefabHandler != null && m_NetworkManager.PrefabHandler.TryGetHandler(prefabIdHash, out var customHandler))
            {
                var obj = customHandler.Instantiate(ownerClientId, position, rotation);
                if (obj != null)
                {
                    obj.m_NetworkManager = m_NetworkManager;
                    if (synchronizeTransform) obj.transform.localScale = scale;
                }
                return obj;
            }

            GameObject prefab = m_NetworkManager.ResolvePrefabByHash(prefabIdHash);
            if (prefab == null)
            {
                NetworkLog.LogError($"Failed to find registered NetworkPrefab with hash {prefabIdHash}.");
                return null;
            }

            var go = synchronizeTransform
                ? UnityEngine.Object.Instantiate(prefab, position, rotation)
                : UnityEngine.Object.Instantiate(prefab);
            if (synchronizeTransform)
            {
                go.transform.localScale = scale;
            }
            var netObj = go.GetComponent<NetworkObject>();
            if (netObj != null)
            {
                netObj.m_NetworkManager = m_NetworkManager;
            }
            return netObj;
        }

        internal void SpawnNetworkObjectLocally(
            NetworkObject networkObject,
            ulong networkId,
            bool isSceneObject,
            bool isPlayerObject,
            ulong ownerClientId,
            bool readPayload,
            FastBufferReader reader)
        {
            if (networkObject == null || m_NetworkManager == null) return;

            if (networkId == 0UL)
            {
                networkId = GetNetworkObjectId();
            }

            networkObject.m_NetworkManager = m_NetworkManager;
            networkObject.m_NetworkObjectId = networkId;
            networkObject.m_OwnerClientId = ownerClientId;
            networkObject.m_IsPlayerObject = isPlayerObject;
            networkObject.m_IsSceneObject = isSceneObject;
            networkObject.RefreshChildBehaviours();

            // Initialize all NetworkVariable fields BEFORE reading payload and BEFORE OnNetworkSpawn
            for (int i = 0; i < networkObject.ChildNetworkBehaviours.Count; i++)
            {
                networkObject.ChildNetworkBehaviours[i]?.InitializeVariables();
            }

            // Read initial NetworkVariables & OnSynchronize BEFORE OnNetworkSpawn (guaranteed NGO order!)
            if (readPayload && reader.IsInitialized)
            {
                reader.ReadUnmanagedSafe(out ushort behaviourCount);
                for (int i = 0; i < behaviourCount; i++)
                {
                    var nb = i < networkObject.ChildNetworkBehaviours.Count ? networkObject.ChildNetworkBehaviours[i] : null;
                    if (nb != null)
                    {
                        nb.ReadNetworkVariablesFull(reader);
                        reader.ReadUnmanagedSafe(out int syncLen);
                        if (syncLen > 0)
                        {
                            using var subReader = new FastBufferReader(reader, Unity.Collections.Allocator.Temp, syncLen, reader.Position);
                            nb.ReadSynchronizePayload(subReader);
                            reader.Seek(reader.Position + syncLen);
                        }
                    }
                    else
                    {
                        // Skip unknown behaviour entries safely
                        break;
                    }
                }
            }

            // Populate initial observers on server
            networkObject.Observers.Clear();
            if (m_NetworkManager.IsServer)
            {
                if (m_NetworkManager.IsHost)
                {
                    networkObject.Observers.Add(NetworkManager.ServerClientId);
                }
                if (networkObject.SpawnWithObservers)
                {
                    var ids = m_NetworkManager.ConnectedClientsIds;
                    for (int i = 0; i < ids.Count; i++)
                    {
                        ulong cid = ids[i];
                        if (networkObject.CheckObjectVisibility == null || networkObject.CheckObjectVisibility(cid))
                        {
                            networkObject.Observers.Add(cid);
                        }
                    }
                }
            }

            networkObject.m_IsSpawned = true;
            SpawnedObjects[networkId] = networkObject;
            SpawnedObjectsList.Add(networkObject);
            AddToOwnershipTable(networkObject, ownerClientId);

            if (isPlayerObject)
            {
                if (!m_PlayerObjects.Contains(networkObject))
                {
                    m_PlayerObjects.Add(networkObject);
                }
                if (m_NetworkManager.TryGetConnectedClient(ownerClientId, out var client))
                {
                    client.PlayerObject = networkObject;
                }
            }

            // Guaranteed spawn callback sequence:
            // 1. OnNetworkPreSpawn
            var nmRef = m_NetworkManager;
            for (int i = 0; i < networkObject.ChildNetworkBehaviours.Count; i++)
            {
                var nb = networkObject.ChildNetworkBehaviours[i];
                if (nb == null) continue;
                nb.m_IsSpawned = true;
                nb.InvokeOnNetworkPreSpawn(ref nmRef);
            }

            // 2. OnNetworkSpawn (in NetworkBehaviourId order)
            for (int i = 0; i < networkObject.ChildNetworkBehaviours.Count; i++)
            {
                var nb = networkObject.ChildNetworkBehaviours[i];
                if (nb == null) continue;
                nb.OnNetworkSpawn();
            }

            // 3. OnNetworkPostSpawn
            for (int i = 0; i < networkObject.ChildNetworkBehaviours.Count; i++)
            {
                var nb = networkObject.ChildNetworkBehaviours[i];
                if (nb == null) continue;
                nb.InvokeOnNetworkPostSpawn();
            }

            // 4. OnNetworkSessionSynchronized
            for (int i = 0; i < networkObject.ChildNetworkBehaviours.Count; i++)
            {
                var nb = networkObject.ChildNetworkBehaviours[i];
                if (nb == null) continue;
                nb.InvokeOnNetworkSessionSynchronized();
            }

            // Initial state has been synchronized/captured; clear pre-spawn dirty flags so we don't double-send deltas
            if (m_NetworkManager.IsServer)
            {
                for (int i = 0; i < networkObject.ChildNetworkBehaviours.Count; i++)
                {
                    networkObject.ChildNetworkBehaviours[i]?.ResetAllVariableDirtyStates();
                }
            }
        }

        internal void DespawnObjectLocally(NetworkObject networkObject, bool destroyGameObject)
        {
            if (networkObject == null || !networkObject.m_IsSpawned) return;

            for (int i = 0; i < networkObject.ChildNetworkBehaviours.Count; i++)
            {
                networkObject.ChildNetworkBehaviours[i]?.OnNetworkPreDespawn();
            }

            for (int i = 0; i < networkObject.ChildNetworkBehaviours.Count; i++)
            {
                var nb = networkObject.ChildNetworkBehaviours[i];
                if (nb == null) continue;
                nb.OnNetworkDespawn();
                nb.m_IsSpawned = false;
                nb.m_IsDirtyQueued = false;
            }

            ulong netId = networkObject.m_NetworkObjectId;
            ulong ownerId = networkObject.m_OwnerClientId;

            networkObject.m_IsSpawned = false;
            networkObject.Observers.Clear();
            SpawnedObjects.Remove(netId);
            SpawnedObjectsList.Remove(networkObject);
            RemoveFromOwnershipTable(networkObject, ownerId);

            if (networkObject.m_IsPlayerObject)
            {
                m_PlayerObjects.Remove(networkObject);
                if (m_NetworkManager != null && m_NetworkManager.TryGetConnectedClient(ownerId, out var client) && client.PlayerObject == networkObject)
                {
                    client.PlayerObject = null;
                }
            }

            if (m_NetworkManager != null && m_NetworkManager.NetworkConfig != null && m_NetworkManager.NetworkConfig.RecycleNetworkIds)
            {
                m_ReleasedNetworkIds.Enqueue((netId, Time.realtimeSinceStartup + m_NetworkManager.NetworkConfig.NetworkIdRecycleDelay));
            }

            if (destroyGameObject && networkObject != null && networkObject.gameObject != null)
            {
                if (m_NetworkManager != null && m_NetworkManager.PrefabHandler != null
                    && m_NetworkManager.PrefabHandler.TryGetHandler(networkObject.PrefabIdHash, out var customHandler))
                {
                    customHandler.Destroy(networkObject);
                }
                else
                {
                    UnityEngine.Object.Destroy(networkObject.gameObject);
                }
            }
        }

        internal void AddToOwnershipTable(NetworkObject obj, ulong ownerClientId)
        {
            if (!OwnershipToObjectsTable.TryGetValue(ownerClientId, out var dict))
            {
                dict = new Dictionary<ulong, NetworkObject>(8);
                OwnershipToObjectsTable[ownerClientId] = dict;
            }
            dict[obj.NetworkObjectId] = obj;
        }

        internal void RemoveFromOwnershipTable(NetworkObject obj, ulong ownerClientId)
        {
            if (OwnershipToObjectsTable.TryGetValue(ownerClientId, out var dict))
            {
                dict.Remove(obj.NetworkObjectId);
            }
        }

        internal void UpdateOwnershipTable(NetworkObject obj, ulong previousOwner, ulong newOwner)
        {
            RemoveFromOwnershipTable(obj, previousOwner);
            AddToOwnershipTable(obj, newOwner);
            InternalOnOwnershipChanged(previousOwner, newOwner);
        }

        protected virtual void InternalOnOwnershipChanged(ulong perviousOwner, ulong newOwner)
        {
        }

        public NetworkObject[] GetClientOwnedObjects(ulong clientId)
        {
            if (!OwnershipToObjectsTable.TryGetValue(clientId, out var dict) || dict.Count == 0)
            {
                return Array.Empty<NetworkObject>();
            }
            var result = new NetworkObject[dict.Count];
            int idx = 0;
            foreach (var kv in dict)
            {
                result[idx++] = kv.Value;
            }
            return result;
        }

        public NetworkObject GetLocalPlayerObject()
        {
            if (m_NetworkManager == null) return null;
            return GetPlayerNetworkObject(m_NetworkManager.LocalClientId);
        }

        public NetworkObject GetPlayerNetworkObject(ulong clientId)
        {
            for (int i = 0; i < m_PlayerObjects.Count; i++)
            {
                if (m_PlayerObjects[i] != null && m_PlayerObjects[i].OwnerClientId == clientId)
                {
                    return m_PlayerObjects[i];
                }
            }
            return null;
        }

        public List<NetworkObject> GetPlayerNetworkObjects(ulong clientId)
        {
            var list = new List<NetworkObject>();
            for (int i = 0; i < m_PlayerObjects.Count; i++)
            {
                if (m_PlayerObjects[i] != null && m_PlayerObjects[i].OwnerClientId == clientId)
                {
                    list.Add(m_PlayerObjects[i]);
                }
            }
            return list;
        }

        public List<ulong> GetConnectedPlayers()
        {
            var list = new List<ulong>(m_PlayerObjects.Count);
            for (int i = 0; i < m_PlayerObjects.Count; i++)
            {
                if (m_PlayerObjects[i] != null)
                {
                    list.Add(m_PlayerObjects[i].OwnerClientId);
                }
            }
            return list;
        }

        internal void DespawnAllAndClear(bool destroyObjects)
        {
            var copy = new List<NetworkObject>(SpawnedObjectsList);
            for (int i = 0; i < copy.Count; i++)
            {
                if (copy[i] != null && copy[i].IsSpawned)
                {
                    DespawnObjectLocally(copy[i], destroyObjects && !(copy[i].IsSceneObject ?? false));
                }
            }
            SpawnedObjects.Clear();
            SpawnedObjectsList.Clear();
            OwnershipToObjectsTable.Clear();
            m_PlayerObjects.Clear();
            m_ReleasedNetworkIds.Clear();
        }
    }
}
