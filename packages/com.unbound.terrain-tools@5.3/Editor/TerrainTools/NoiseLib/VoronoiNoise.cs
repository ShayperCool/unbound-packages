namespace UnityEditor.TerrainTools
{
    internal class VoronoiNoise : NoiseType<VoronoiNoise>
    {
        public override string GetName() => "Voronoi";
        public override int GetPassBaseIndex() => 12;
    }
}
