using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.ShaderGraph
{
    [Serializable]
    public class HeatmapEntry
    {
        [SerializeField] internal string m_NodeName;
        [SerializeField] internal int m_Category;
    }

    [Serializable]
    public class HeatmapEntries
    {
        [SerializeField] private List<HeatmapEntry> m_Entries = new List<HeatmapEntry>();
    }

    public class ShaderGraphHeatmapValues : ScriptableObject
    {
        [SerializeField] internal Color[] m_Colors = new[]
        {
            new Color(0.2f, 0.65f, 0.35f, 1f),
            new Color(0.85f, 0.75f, 0.2f, 1f),
            new Color(0.9f, 0.45f, 0.15f, 1f),
            new Color(0.85f, 0.2f, 0.2f, 1f),
        };
        [SerializeField] private HeatmapEntries m_Nodes = new HeatmapEntries();
        [SerializeField] private HeatmapEntries m_Subgraphs = new HeatmapEntries();
    }
}
