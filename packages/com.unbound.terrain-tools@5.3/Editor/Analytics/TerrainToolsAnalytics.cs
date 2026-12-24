using System;

namespace UnityEditor.TerrainTools
{
    public static class TerrainToolsAnalytics
    {
        public interface IBrushParameter
        {
            string Name { get; set; }
            Type ParameterType();
        }

        [Serializable]
        internal struct BrushParameterData
        {
            public string name;
            public string value;
        }
    }
}
