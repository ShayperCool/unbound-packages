namespace UnityEditor.TerrainTools.Erosion
{
    internal class ErosionBrushSizeVariator : BrushSizeVariator
    {
        public ErosionBrushSizeVariator(string toolName, IBrushEventHandler eventHandler, IBrushTerrainCache terrainCache)
            : base(toolName, eventHandler, terrainCache) { }
    }
}
