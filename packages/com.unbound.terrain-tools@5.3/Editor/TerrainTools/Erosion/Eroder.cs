namespace UnityEditor.TerrainTools
{
    internal interface ITerrainEroder
    {
        void ErodeHeightmap(UnityEngine.Vector3 terrainDimensions, UnityEngine.Rect domainRect, UnityEngine.Vector2 texelSize, bool invertEffect = false);
        void ResetTool();
    }
}
