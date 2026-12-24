#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    internal class TileDragAndDropManager : ScriptableSingleton<TileDragAndDropManager>
    {
        [SerializeField]
        private string m_LastUserTileAssetPath;

        internal string lastUserTileAssetPath
        {
            get => m_LastUserTileAssetPath;
            set => m_LastUserTileAssetPath = value;
        }
    }
}
#endif
