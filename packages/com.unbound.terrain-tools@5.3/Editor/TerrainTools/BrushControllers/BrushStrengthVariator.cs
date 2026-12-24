namespace UnityEditor.TerrainTools
{
    internal class BrushStrengthVariator : BaseBrushVariator, IBrushStrengthController
    {
        public float brushStrength { get; set; } = 0.5f;
        public float brushStrengthJitter { get; set; }
        public float brushStrengthMax { get; set; } = 1f;
        public float brushStrengthMin { get; set; } = 0f;
        public float brushStrengthVal => brushStrength;

        public BrushStrengthVariator(string toolName, IBrushEventHandler eventHandler, IBrushTerrainCache terrainCache)
            : base(toolName, eventHandler, terrainCache) { }
    }
}
