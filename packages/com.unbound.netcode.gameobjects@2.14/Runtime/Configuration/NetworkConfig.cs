using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Netcode
{
    public enum NetworkPrefabOverride
    {
        None = 0,
        Prefab = 1,
        Hash = 2,
    }

    [Serializable]
    public class NetworkPrefab
    {
        public NetworkPrefabOverride Override;
        public GameObject Prefab;
        public GameObject SourcePrefabToOverride;
        public uint SourceHashToOverride;
        public GameObject OverridingTargetPrefab;

        public uint SourcePrefabGlobalObjectIdHash
        {
            get
            {
                if (Override == NetworkPrefabOverride.Hash)
                {
                    return SourceHashToOverride;
                }
                GameObject src = Override == NetworkPrefabOverride.Prefab ? SourcePrefabToOverride : Prefab;
                if (src != null && src.TryGetComponent<NetworkObject>(out var no))
                {
                    return no.PrefabIdHash;
                }
                return 0u;
            }
        }

        public uint TargetPrefabGlobalObjectIdHash
        {
            get
            {
                GameObject target = Override != NetworkPrefabOverride.None ? OverridingTargetPrefab : Prefab;
                if (target != null && target.TryGetComponent<NetworkObject>(out var no))
                {
                    return no.PrefabIdHash;
                }
                return 0u;
            }
        }

        public NetworkPrefab() { }

        public bool Equals(NetworkPrefab other)
        {
            if (other == null) return false;
            return Override == other.Override
                && Prefab == other.Prefab
                && SourcePrefabToOverride == other.SourcePrefabToOverride
                && SourceHashToOverride == other.SourceHashToOverride
                && OverridingTargetPrefab == other.OverridingTargetPrefab;
        }

        public bool Validate(int index = -1)
        {
            if (Override == NetworkPrefabOverride.None)
            {
                return Prefab != null && Prefab.GetComponent<NetworkObject>() != null;
            }
            if (Override == NetworkPrefabOverride.Prefab)
            {
                return SourcePrefabToOverride != null && OverridingTargetPrefab != null;
            }
            if (Override == NetworkPrefabOverride.Hash)
            {
                return SourceHashToOverride != 0u && OverridingTargetPrefab != null;
            }
            return false;
        }

        public override string ToString()
        {
            return $"NetworkPrefab(Override={Override}, Prefab={(Prefab != null ? Prefab.name : "null")}, SourceHash={SourcePrefabGlobalObjectIdHash})";
        }
    }

    [Serializable]
    public class NetworkPrefabs
    {
        [SerializeField]
        public List<NetworkPrefabsList> NetworkPrefabsLists = new List<NetworkPrefabsList>();

        [NonSerialized]
        public Dictionary<uint, NetworkPrefab> NetworkPrefabOverrideLinks = new Dictionary<uint, NetworkPrefab>();

        [NonSerialized]
        public Dictionary<uint, uint> OverrideToNetworkPrefab = new Dictionary<uint, uint>();

        [NonSerialized]
        private readonly List<NetworkPrefab> m_Prefabs = new List<NetworkPrefab>();

        public IReadOnlyList<NetworkPrefab> Prefabs => m_Prefabs;

        public NetworkPrefabs() { }

        public void Initialize(bool warnInvalid = true)
        {
            m_Prefabs.Clear();
            NetworkPrefabOverrideLinks.Clear();
            OverrideToNetworkPrefab.Clear();

            if (NetworkPrefabsLists == null) return;
            var seenHashes = new Dictionary<uint, GameObject>(16);
            for (int i = 0; i < NetworkPrefabsLists.Count; i++)
            {
                var list = NetworkPrefabsLists[i];
                if (list == null || list.List == null) continue;
                NetworkPrefabsList.DeduplicatePrefabHashes(list.List, seenHashes);
                for (int j = 0; j < list.List.Count; j++)
                {
                    var np = list.List[j];
                    if (np == null) continue;
                    AddInternal(np);
                }
            }
        }

        private bool AddInternal(NetworkPrefab networkPrefab)
        {
            if (networkPrefab == null) return false;
            m_Prefabs.Add(networkPrefab);
            uint srcHash = networkPrefab.SourcePrefabGlobalObjectIdHash;
            uint targetHash = networkPrefab.TargetPrefabGlobalObjectIdHash;
            if (srcHash != 0u)
            {
                NetworkPrefabOverrideLinks[srcHash] = networkPrefab;
            }
            if (targetHash != 0u && srcHash != 0u)
            {
                OverrideToNetworkPrefab[targetHash] = srcHash;
            }
            return true;
        }

        public bool Add(NetworkPrefab networkPrefab)
        {
            if (networkPrefab == null || Contains(networkPrefab)) return false;
            return AddInternal(networkPrefab);
        }

        public void Remove(NetworkPrefab prefab)
        {
            if (prefab == null) return;
            for (int i = m_Prefabs.Count - 1; i >= 0; i--)
            {
                if (m_Prefabs[i].Equals(prefab))
                {
                    m_Prefabs.RemoveAt(i);
                }
            }
            uint srcHash = prefab.SourcePrefabGlobalObjectIdHash;
            if (srcHash != 0u) NetworkPrefabOverrideLinks.Remove(srcHash);
        }

        public void Remove(GameObject prefab)
        {
            if (prefab == null) return;
            for (int i = m_Prefabs.Count - 1; i >= 0; i--)
            {
                if (m_Prefabs[i].Prefab == prefab || m_Prefabs[i].SourcePrefabToOverride == prefab)
                {
                    uint h = m_Prefabs[i].SourcePrefabGlobalObjectIdHash;
                    if (h != 0u) NetworkPrefabOverrideLinks.Remove(h);
                    m_Prefabs.RemoveAt(i);
                }
            }
        }

        public bool Contains(NetworkPrefab prefab)
        {
            if (prefab == null) return false;
            for (int i = 0; i < m_Prefabs.Count; i++)
            {
                if (m_Prefabs[i].Equals(prefab)) return true;
            }
            return false;
        }

        public bool Contains(GameObject prefab)
        {
            if (prefab == null) return false;
            for (int i = 0; i < m_Prefabs.Count; i++)
            {
                var p = m_Prefabs[i];
                if (p.Prefab == prefab || p.SourcePrefabToOverride == prefab || p.OverridingTargetPrefab == prefab)
                {
                    return true;
                }
            }
            return false;
        }

        internal GameObject GetPrefabByHash(uint hash)
        {
            if (NetworkPrefabOverrideLinks.TryGetValue(hash, out var np))
            {
                return np.Override != NetworkPrefabOverride.None ? np.OverridingTargetPrefab : np.Prefab;
            }
            for (int i = 0; i < m_Prefabs.Count; i++)
            {
                var p = m_Prefabs[i];
                if (p.SourcePrefabGlobalObjectIdHash == hash || p.TargetPrefabGlobalObjectIdHash == hash)
                {
                    return p.Override != NetworkPrefabOverride.None ? p.OverridingTargetPrefab : p.Prefab;
                }
            }
            return null;
        }
    }

    public interface INetworkPrefabInstanceHandler
    {
        NetworkObject Instantiate(ulong ownerClientId, Vector3 position, Quaternion rotation);
        void Destroy(NetworkObject networkObject);
    }

    internal interface INetworkPrefabInstanceHandlerWithData : INetworkPrefabInstanceHandler
    {
        bool HandlesDataType<TK>();
        NetworkObject Instantiate(ulong ownerClientId, Vector3 position, Quaternion rotation, byte[] instantiationData);
    }

    public abstract class NetworkPrefabInstanceHandlerWithData<T> : INetworkPrefabInstanceHandlerWithData
        where T : struct, INetworkSerializable
    {
        public abstract NetworkObject Instantiate(ulong ownerClientId, Vector3 position, Quaternion rotation, T instantiationData);
        public abstract void Destroy(NetworkObject networkObject);

        NetworkObject INetworkPrefabInstanceHandler.Instantiate(ulong ownerClientId, Vector3 position, Quaternion rotation)
        {
            return Instantiate(ownerClientId, position, rotation, default);
        }

        bool INetworkPrefabInstanceHandlerWithData.HandlesDataType<TK>()
        {
            return typeof(TK) == typeof(T);
        }

        NetworkObject INetworkPrefabInstanceHandlerWithData.Instantiate(ulong ownerClientId, Vector3 position, Quaternion rotation, byte[] instantiationData)
        {
            T data = default;
            if (instantiationData != null && instantiationData.Length > 0)
            {
                using var reader = new FastBufferReader(instantiationData, Allocator.Temp);
                reader.ReadNetworkSerializable(out data);
            }
            return Instantiate(ownerClientId, position, rotation, data);
        }
    }

    public class NetworkPrefabHandler
    {
        private readonly Dictionary<uint, INetworkPrefabInstanceHandler> m_Handlers = new Dictionary<uint, INetworkPrefabInstanceHandler>();
        private readonly Dictionary<uint, GameObject> m_Overrides = new Dictionary<uint, GameObject>();
        private readonly Dictionary<uint, byte[]> m_InstantiationData = new Dictionary<uint, byte[]>();
        internal NetworkManager NetworkManager;

        public NetworkPrefabHandler() { }

        public bool AddHandler(uint globalObjectIdHash, INetworkPrefabInstanceHandler instanceHandler)
        {
            if (globalObjectIdHash == 0u || instanceHandler == null) return false;
            m_Handlers[globalObjectIdHash] = instanceHandler;
            return true;
        }

        public bool AddHandler(NetworkObject prefabAssetNetworkObject, INetworkPrefabInstanceHandler instanceHandler)
        {
            if (prefabAssetNetworkObject == null) return false;
            return AddHandler(prefabAssetNetworkObject.PrefabIdHash, instanceHandler);
        }

        public bool AddHandler(GameObject networkPrefabAsset, INetworkPrefabInstanceHandler instanceHandler)
        {
            if (networkPrefabAsset == null || !networkPrefabAsset.TryGetComponent<NetworkObject>(out var no)) return false;
            return AddHandler(no.PrefabIdHash, instanceHandler);
        }

        public bool RemoveHandler(uint globalObjectIdHash) => m_Handlers.Remove(globalObjectIdHash);

        public bool RemoveHandler(NetworkObject networkObject)
            => networkObject != null && RemoveHandler(networkObject.PrefabIdHash);

        public bool RemoveHandler(GameObject networkPrefabAsset)
            => networkPrefabAsset != null && networkPrefabAsset.TryGetComponent<NetworkObject>(out var no) && RemoveHandler(no.PrefabIdHash);

        public void AddNetworkPrefab(GameObject prefab)
        {
            NetworkManager?.AddNetworkPrefab(prefab);
        }

        public void RemoveNetworkPrefab(GameObject prefab)
        {
            NetworkManager?.RemoveNetworkPrefab(prefab);
        }

        public GameObject GetNetworkPrefabOverride(GameObject gameObject)
        {
            if (gameObject == null) return null;
            if (gameObject.TryGetComponent<NetworkObject>(out var no) && m_Overrides.TryGetValue(no.PrefabIdHash, out var over))
            {
                return over;
            }
            return gameObject;
        }

        public void RegisterHostGlobalObjectIdHashValues(GameObject sourceNetworkPrefab, List<GameObject> networkPrefabOverrides)
        {
            if (sourceNetworkPrefab == null || networkPrefabOverrides == null) return;
            if (!sourceNetworkPrefab.TryGetComponent<NetworkObject>(out var srcNo)) return;
            for (int i = 0; i < networkPrefabOverrides.Count; i++)
            {
                var ov = networkPrefabOverrides[i];
                if (ov != null)
                {
                    m_Overrides[srcNo.PrefabIdHash] = ov;
                }
            }
        }

        public void SetInstantiationData<T>(NetworkObject networkObject, T instantiationData) where T : struct, INetworkSerializable
        {
            if (networkObject == null) return;
            using var writer = new FastBufferWriter(64, Allocator.Temp, 65536);
            writer.WriteNetworkSerializable(in instantiationData);
            m_InstantiationData[networkObject.PrefabIdHash] = writer.ToArray();
        }

        public void SetInstantiationData<T>(GameObject gameObject, T instantiationData) where T : struct, INetworkSerializable
        {
            if (gameObject != null && gameObject.TryGetComponent<NetworkObject>(out var no))
            {
                SetInstantiationData(no, instantiationData);
            }
        }

        internal bool TryGetHandler(uint prefabHash, out INetworkPrefabInstanceHandler handler)
            => m_Handlers.TryGetValue(prefabHash, out handler);

        internal bool TryGetInstantiationData(uint prefabHash, out byte[] data)
            => m_InstantiationData.TryGetValue(prefabHash, out data);
    }

    [Serializable]
    public class NetworkConfig
    {
        public const int RttAverageSamples = 5;
        public const int RttWindowSize = 64;

        public ushort ProtocolVersion = 0;
        public NetworkTransport NetworkTransport;
        public GameObject PlayerPrefab;
        public NetworkPrefabs Prefabs = new NetworkPrefabs();
        public uint TickRate = 30;
        public int ClientConnectionBufferTimeout = 10;
        public bool ConnectionApproval = false;
        public byte[] ConnectionData = Array.Empty<byte>();
        public bool EnableTimeResync = false;
        public int TimeResyncInterval = 30;
        public bool EnsureNetworkVariableLengthSafety = false;
        public bool EnableSceneManagement = true;
        public bool ForceSamePrefabs = true;
        public bool RecycleNetworkIds = true;
        public float NetworkIdRecycleDelay = 120f;
        public HashSize RpcHashSize = HashSize.VarIntFourBytes;
        public int LoadSceneTimeOut = 120;
        public float SpawnTimeout = 10f;
        public bool EnableNetworkLogs = true;
        public NetworkTopologyTypes NetworkTopology = NetworkTopologyTypes.ClientServer;
        public bool UseCMBService = false;
        public bool AutoSpawnPlayerPrefabClientSide = true;
        public bool NetworkProfilingMetrics = true;

        [SerializeField]
        [FormerlySerializedAs("NetworkPrefabs")]
        internal List<NetworkPrefab> OldPrefabList = new List<NetworkPrefab>();

        [NonSerialized]
        private ulong? m_CachedConfigHash;

        public NetworkConfig() { }

        public ulong GetConfig(bool cache = true)
        {
            if (cache && m_CachedConfigHash.HasValue)
            {
                return m_CachedConfigHash.Value;
            }

            ulong hash = 14695981039346656037UL;
            void Mix(ulong v)
            {
                hash ^= v;
                hash *= 1099511628211UL;
            }

            Mix(ProtocolVersion);
            Mix(TickRate);
            Mix(EnableSceneManagement ? 1UL : 0UL);
            Mix(EnsureNetworkVariableLengthSafety ? 1UL : 0UL);
            Mix(ForceSamePrefabs ? 1UL : 0UL);
            Mix(RecycleNetworkIds ? 1UL : 0UL);
            Mix((ulong)RpcHashSize);
            Mix((ulong)NetworkTopology);
            Mix(ConnectionApproval ? 1UL : 0UL);

            if (ForceSamePrefabs && Prefabs != null && Prefabs.Prefabs != null)
            {
                var list = Prefabs.Prefabs;
                var hashes = new List<uint>(list.Count);
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null) hashes.Add(list[i].SourcePrefabGlobalObjectIdHash);
                }
                hashes.Sort();
                for (int i = 0; i < hashes.Count; i++)
                {
                    Mix(hashes[i]);
                }
            }

            if (cache)
            {
                m_CachedConfigHash = hash;
            }
            return hash;
        }

        public bool CompareConfig(ulong hash)
        {
            return GetConfig(cache: false) == hash;
        }

        public string ToBase64()
        {
            using var writer = new FastBufferWriter(128, Allocator.Temp, 4096);
            writer.WriteValueSafe(ProtocolVersion);
            writer.WriteValueSafe(TickRate);
            writer.WriteValueSafe(ClientConnectionBufferTimeout);
            writer.WriteValueSafe(ConnectionApproval);
            writer.WriteValueSafe(EnableTimeResync);
            writer.WriteValueSafe(TimeResyncInterval);
            writer.WriteValueSafe(EnsureNetworkVariableLengthSafety);
            writer.WriteValueSafe(EnableSceneManagement);
            writer.WriteValueSafe(ForceSamePrefabs);
            writer.WriteValueSafe(RecycleNetworkIds);
            writer.WriteValueSafe(NetworkIdRecycleDelay);
            writer.WriteByteSafe((byte)RpcHashSize);
            writer.WriteValueSafe(LoadSceneTimeOut);
            writer.WriteValueSafe(SpawnTimeout);
            writer.WriteValueSafe(EnableNetworkLogs);
            writer.WriteValueSafe((int)NetworkTopology);
            writer.WriteValueSafe(UseCMBService);
            writer.WriteValueSafe(AutoSpawnPlayerPrefabClientSide);
            writer.WriteValueSafe(NetworkProfilingMetrics);
            return Convert.ToBase64String(writer.ToArray());
        }

        public void FromBase64(string base64)
        {
            if (string.IsNullOrEmpty(base64)) return;
            byte[] bytes = Convert.FromBase64String(base64);
            using var reader = new FastBufferReader(bytes, Allocator.Temp);
            reader.ReadValueSafe(out ProtocolVersion);
            reader.ReadValueSafe(out TickRate);
            reader.ReadValueSafe(out ClientConnectionBufferTimeout);
            reader.ReadValueSafe(out ConnectionApproval);
            reader.ReadValueSafe(out EnableTimeResync);
            reader.ReadValueSafe(out TimeResyncInterval);
            reader.ReadValueSafe(out EnsureNetworkVariableLengthSafety);
            reader.ReadValueSafe(out EnableSceneManagement);
            reader.ReadValueSafe(out ForceSamePrefabs);
            reader.ReadValueSafe(out RecycleNetworkIds);
            reader.ReadValueSafe(out NetworkIdRecycleDelay);
            reader.ReadByteSafe(out byte hashSizeByte);
            RpcHashSize = (HashSize)hashSizeByte;
            reader.ReadValueSafe(out LoadSceneTimeOut);
            reader.ReadValueSafe(out SpawnTimeout);
            reader.ReadValueSafe(out EnableNetworkLogs);
            reader.ReadValueSafe(out int topology);
            NetworkTopology = (NetworkTopologyTypes)topology;
            reader.ReadValueSafe(out UseCMBService);
            reader.ReadValueSafe(out AutoSpawnPlayerPrefabClientSide);
            reader.ReadValueSafe(out NetworkProfilingMetrics);
            m_CachedConfigHash = null;
        }
    }
}
