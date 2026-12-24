namespace UnityEditor.TerrainTools
{
    internal class RidgeNoise : NoiseType<RidgeNoise>
    {
        public override string GetName() => "Ridge";
        public override int GetPassBaseIndex() => 6;
    }
}
