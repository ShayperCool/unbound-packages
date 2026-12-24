#if UNITY_EDITOR
namespace UnityEditor.U2D.Sprites
{
    internal interface IAssetDatabase
    {
        string GetAssetPath(UnityEngine.Object obj);
    }

    internal class AssetDatabaseSystem : IAssetDatabase
    {
        public string GetAssetPath(UnityEngine.Object obj)
        {
            return obj != null ? AssetDatabase.GetAssetPath(obj) : string.Empty;
        }
    }
}
#endif
