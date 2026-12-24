namespace UnityEditor.TerrainTools
{
    public interface IBrushSpacingController : IBrushController
    {
        bool allowPaint { get; set; }
        float brushSpacing { get; set; }
    }
}
