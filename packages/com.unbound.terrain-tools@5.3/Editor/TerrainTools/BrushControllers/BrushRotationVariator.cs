namespace UnityEditor.TerrainTools
{
    internal class BrushRotationVariator : BaseBrushVariator, IBrushRotationController
    {
        public float brushRotation { get; set; }
        public float brushRotationJitter { get; set; }
        public float brushRotationVal => brushRotation;
        public float currentRotation => brushRotation;

        public BrushRotationVariator(string toolName, IBrushEventHandler eventHandler, IBrushTerrainCache terrainCache)
            : base(toolName, eventHandler, terrainCache) { }
    }
}
