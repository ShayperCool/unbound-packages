using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.TerrainTools
{
    [Serializable]
    internal class Layer
    {
        public bool IsSelected;
        public TerrainLayer AssignedLayer;
    }

    internal class TerrainPalette : ScriptableObject
    {
        public List<TerrainLayer> PaletteLayers = new List<TerrainLayer>();
    }
}
