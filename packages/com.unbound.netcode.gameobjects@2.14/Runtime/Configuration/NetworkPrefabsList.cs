using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Netcode
{
    [CreateAssetMenu(fileName = "NetworkPrefabsList", menuName = "Netcode/Network Prefabs List")]
    public class NetworkPrefabsList : ScriptableObject
    {
        [SerializeField]
        internal bool IsDefault;

        [SerializeField]
        [FormerlySerializedAs("Prefabs")]
        internal List<NetworkPrefab> List = new List<NetworkPrefab>();

        public IReadOnlyList<NetworkPrefab> PrefabList => List;

        public NetworkPrefabsList() { }

        private void OnEnable()
        {
            DeduplicatePrefabHashes(List);
        }

        internal static void DeduplicatePrefabHashes(IList<NetworkPrefab> prefabs, Dictionary<uint, GameObject> seen = null)
        {
            if (prefabs == null || prefabs.Count == 0) return;
            seen ??= new Dictionary<uint, GameObject>(prefabs.Count);
            for (int i = 0; i < prefabs.Count; i++)
            {
                var np = prefabs[i];
                if (np == null) continue;
                EnsureUniqueHashForPrefab(np.Prefab, seen);
                if (np.SourcePrefabToOverride != null && np.SourcePrefabToOverride != np.Prefab)
                {
                    EnsureUniqueHashForPrefab(np.SourcePrefabToOverride, seen);
                }
                if (np.OverridingTargetPrefab != null && np.OverridingTargetPrefab != np.Prefab && np.OverridingTargetPrefab != np.SourcePrefabToOverride)
                {
                    EnsureUniqueHashForPrefab(np.OverridingTargetPrefab, seen);
                }
            }
        }

        private static void EnsureUniqueHashForPrefab(GameObject prefab, Dictionary<uint, GameObject> seen)
        {
            if (prefab == null || !prefab.TryGetComponent<NetworkObject>(out var no)) return;
            uint origHash = no.GlobalObjectIdHash;
            if (origHash == 0u || (seen.TryGetValue(origHash, out var existing) && existing != prefab))
            {
                string baseKey = $"{origHash}:{prefab.name}";
                uint candidate = NetcodeHashing.Hash32(baseKey);
                int salt = 1;
                while (candidate == 0u || (seen.TryGetValue(candidate, out var other) && other != prefab))
                {
                    candidate = NetcodeHashing.Hash32($"{baseKey}:{salt}");
                    salt++;
                }
                no.GlobalObjectIdHash = candidate;
            }
            seen[no.GlobalObjectIdHash] = prefab;
        }

        public void Add(NetworkPrefab prefab)
        {
            if (prefab == null) return;
            if (!Contains(prefab))
            {
                List.Add(prefab);
            }
        }

        public void Remove(NetworkPrefab prefab)
        {
            if (prefab == null) return;
            for (int i = List.Count - 1; i >= 0; i--)
            {
                if (List[i] != null && List[i].Equals(prefab))
                {
                    List.RemoveAt(i);
                }
            }
        }

        public bool Contains(NetworkPrefab prefab)
        {
            if (prefab == null) return false;
            for (int i = 0; i < List.Count; i++)
            {
                if (List[i] != null && List[i].Equals(prefab)) return true;
            }
            return false;
        }

        public bool Contains(GameObject prefab)
        {
            if (prefab == null) return false;
            for (int i = 0; i < List.Count; i++)
            {
                var p = List[i];
                if (p != null && (p.Prefab == prefab || p.SourcePrefabToOverride == prefab || p.OverridingTargetPrefab == prefab))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
