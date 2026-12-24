using System;
using UnityEngine;

[Serializable]
public class TerrainGroup : MonoBehaviour
{
    public int GroupID = 0;

    public void UpdateChildTerrains()
    {
        Terrain[] terrains = GetComponentsInChildren<Terrain>();
        if (terrains == null)
            return;

        for (int i = 0; i < terrains.Length; i++)
        {
            if (terrains[i] != null)
            {
                terrains[i].groupingID = GroupID;
            }
        }
    }

    public void DestroyChildTerrains()
    {
        Terrain[] terrains = GetComponentsInChildren<Terrain>();
        if (terrains == null)
            return;

        for (int i = 0; i < terrains.Length; i++)
        {
            Terrain t = terrains[i];
            if (t != null && t.gameObject != null)
            {
                UnityEngine.Object.DestroyImmediate(t.gameObject);
            }
        }
    }
}
