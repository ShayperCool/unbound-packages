namespace UnityEditor.TerrainTools
{
    internal class NoiseFillShaderGenerator : NoiseShaderGenerator<NoiseFillShaderGenerator>
    {
        public override string GetShaderName(string fractalName) => $"Hidden/TerrainTools/NoiseFill/NoiseFill{fractalName}";
    }
}
