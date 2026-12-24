namespace UnityEditor.TerrainTools
{
    internal class NoiseBlitShaderGenerator : NoiseShaderGenerator<NoiseBlitShaderGenerator>
    {
        public override string GetShaderName(string fractalName) => $"Hidden/TerrainTools/Noise/NoiseBlit/NoiseBlit{fractalName}";
    }
}
