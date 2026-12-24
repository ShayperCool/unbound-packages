#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    internal class SceneViewGridManager : ScriptableSingleton<SceneViewGridManager>
    {
        [SerializeField]
        private GridLayout m_ActiveGridProxy;

        [SerializeField]
        private bool m_RegisteredGridProxy;

        internal GridLayout activeGridProxy
        {
            get => m_ActiveGridProxy;
            set => m_ActiveGridProxy = value;
        }

        internal bool registeredGridProxy
        {
            get => m_RegisteredGridProxy;
            set => m_RegisteredGridProxy = value;
        }
    }
}
#endif
