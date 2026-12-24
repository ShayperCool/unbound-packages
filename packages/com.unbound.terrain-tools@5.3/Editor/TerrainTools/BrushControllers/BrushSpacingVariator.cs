namespace UnityEditor.TerrainTools
{
    internal class BrushSpacingVariator : BaseBrushVariator, IBrushSpacingController
    {
        public bool allowPaint { get; set; } = true;
        public float brushSpacing { get; set; }

        public BrushSpacingVariator(string toolName, IBrushEventHandler eventHandler, IBrushTerrainCache terrainCache)
            : base(toolName, eventHandler, terrainCache) { }
    }
}
