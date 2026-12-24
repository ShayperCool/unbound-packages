#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    internal abstract class PaintableGrid : ScriptableObject
    {
        private Vector2 m_MousePosition;
        private Vector3Int m_MouseGridPosition;

        public Vector2 mousePosition
        {
            get => m_MousePosition;
            protected set => m_MousePosition = value;
        }

        public Vector3Int mouseGridPosition
        {
            get => m_MouseGridPosition;
            protected set => m_MouseGridPosition = value;
        }

        public virtual bool isActive => false;
    }
}
#endif
