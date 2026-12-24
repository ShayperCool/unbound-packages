namespace UnityEditor.TerrainTools
{
    public interface IBrushSizeController : IBrushController
    {
        float brushSize { get; set; }
        float brushSizeJitter { get; set; }
        float brushSizeMax { get; set; }
        float brushSizeMin { get; set; }
        float brushSizeVal { get; }
    }
}
