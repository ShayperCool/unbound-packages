namespace UnityEditor.TerrainTools
{
    internal class PerlinNoise : NoiseType<PerlinNoise>
    {
        public override string GetName() => "Perlin";
        public override int GetPassBaseIndex() => 0;
    }
}
