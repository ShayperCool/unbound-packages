using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal class BrushScatterVariator : BaseBrushVariator, IBrushScatterController
    {
        public float brushScatter { get; set; }

        public BrushScatterVariator(string toolName, IBrushEventHandler eventHandler, IBrushTerrainCache terrainCache)
            : base(toolName, eventHandler, terrainCache) { }

        public void RequestRandomisation() { }

        public Vector2 ScatterBrushStamp(Vector2 uv, float brushSize)
        {
            if (brushScatter <= 0f)
                return uv;
            Vector2 rnd = UnityEngine.Random.insideUnitCircle * (brushScatter * 0.01f);
            return uv + rnd;
        }
    }
}
