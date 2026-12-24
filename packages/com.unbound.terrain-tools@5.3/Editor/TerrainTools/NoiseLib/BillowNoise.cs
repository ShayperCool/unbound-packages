namespace UnityEditor.TerrainTools
{
    internal class BillowNoise : NoiseType<BillowNoise>
    {
        public override string GetName() => "Billow";
        public override int GetPassBaseIndex() => 3;
    }
}
