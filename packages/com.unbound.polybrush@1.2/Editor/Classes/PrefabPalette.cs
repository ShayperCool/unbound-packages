// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal class PrefabPalette : PolyAsset, IHasDefault
    {
        [SerializeField]
        internal List<PrefabAndSettings> prefabs = new List<PrefabAndSettings>();

        public void SetDefaultValues()
        {
            if (prefabs == null)
                prefabs = new List<PrefabAndSettings>();
            else
                prefabs.Clear();
        }

        internal void AddPrefab(GameObject prefab)
        {
            if (prefab == null)
                return;
            if (prefabs == null)
                prefabs = new List<PrefabAndSettings>();
            prefabs.Add(new PrefabAndSettings(prefab));
        }

        internal int RemoveNullEntries()
        {
            if (prefabs == null)
                return 0;
            return prefabs.RemoveAll(entry => entry == null || entry.gameObject == null);
        }

        internal bool RemovePrefab(GameObject prefab)
        {
            if (prefabs == null || prefab == null)
                return false;
            int removed = prefabs.RemoveAll(entry => entry != null && entry.gameObject == prefab);
            return removed > 0;
        }
    }
}
