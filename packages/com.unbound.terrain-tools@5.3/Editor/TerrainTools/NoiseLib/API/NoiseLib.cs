using System.Collections.Generic;

namespace UnityEditor.TerrainTools
{
    internal static class NoiseLib
    {
        public static readonly string[] NoiseTypeNames = { "Perlin", "Billow", "Ridge", "Value", "Voronoi" };
        public static readonly string[] FractalTypeNames = { "None", "Fbm", "Strata" };

        private static readonly Dictionary<string, int> s_NoiseTypePassBase = new Dictionary<string, int>
        {
            { "Perlin", 0 },
            { "Billow", 3 },
            { "Ridge", 6 },
            { "Value", 9 },
            { "Voronoi", 12 },
        };

        public static int GetNoiseTypePassIndex(string noiseTypeName, int dimensionOffset = 1)
        {
            if (string.IsNullOrEmpty(noiseTypeName) || !s_NoiseTypePassBase.TryGetValue(noiseTypeName, out int baseIdx))
                baseIdx = 0;
            return baseIdx + dimensionOffset;
        }
    }
}
