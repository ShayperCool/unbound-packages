// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Polybrush
{
    [Serializable]
    internal class LoadoutInfo
    {
        [SerializeField]
        internal PrefabPalette palette;

        [SerializeField]
        internal GameObject prefab;

        internal LoadoutInfo()
        {
        }

        internal LoadoutInfo(PrefabPalette palette, GameObject prefab)
        {
            this.palette = palette;
            this.prefab = prefab;
        }
    }

    [Serializable]
    internal class PrefabLoadout
    {
        [SerializeField]
        internal List<LoadoutInfo> infos = new List<LoadoutInfo>();

        internal void Add(PrefabPalette palette, GameObject prefab)
        {
            if (prefab == null)
                return;
            if (infos == null)
                infos = new List<LoadoutInfo>();
            for (int i = 0; i < infos.Count; i++)
            {
                if (infos[i] != null && infos[i].prefab == prefab && infos[i].palette == palette)
                    return;
            }
            infos.Add(new LoadoutInfo(palette, prefab));
        }

        internal void Remove(GameObject prefab)
        {
            if (infos == null || prefab == null)
                return;
            infos.RemoveAll(item => item == null || item.prefab == null || item.prefab == prefab);
        }

        internal void PruneMissing()
        {
            if (infos == null)
                return;
            infos.RemoveAll(item => item == null || item.prefab == null);
        }

        internal void Clear()
        {
            infos?.Clear();
        }
    }
}
