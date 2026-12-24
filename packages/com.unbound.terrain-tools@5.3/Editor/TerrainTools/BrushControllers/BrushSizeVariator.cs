namespace UnityEditor.TerrainTools
{
    internal class BrushSizeVariator : BaseBrushVariator, IBrushSizeController
    {
        public float brushSize { get; set; } = 10f;
        public float brushSizeJitter { get; set; }
        public float brushSizeMax { get; set; } = 100f;
        public float brushSizeMin { get; set; } = 0.1f;
        public float brushSizeVal => brushSize;

        public BrushSizeVariator(string toolName, IBrushEventHandler eventHandler, IBrushTerrainCache terrainCache)
            : base(toolName, eventHandler, terrainCache) { }
    }
}
