namespace UnityEditor.TerrainTools
{
    public interface IBrushStrengthController : IBrushController
    {
        float brushStrength { get; set; }
        float brushStrengthJitter { get; set; }
        float brushStrengthMax { get; set; }
        float brushStrengthMin { get; set; }
        float brushStrengthVal { get; }
    }
}
