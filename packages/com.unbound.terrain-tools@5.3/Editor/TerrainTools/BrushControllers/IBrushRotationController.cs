namespace UnityEditor.TerrainTools
{
    public interface IBrushRotationController : IBrushController
    {
        float brushRotation { get; set; }
        float brushRotationJitter { get; set; }
        float brushRotationVal { get; }
        float currentRotation { get; }
    }
}
