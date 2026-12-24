namespace UnityEditor.TerrainTools
{
    internal class ValueNoise : NoiseType<ValueNoise>
    {
        public override string GetName() => "Value";
        public override int GetPassBaseIndex() => 9;
    }
}
