using UnityEngine;

namespace UnityEditor.U2D.Animation
{
    internal class SpriteCache : TransformCache
    {
        [SerializeField]
        private string m_ID;

        [SerializeField]
        private Rect m_TextureRect;

        [SerializeField]
        private Vector2 m_PivotNormalized;
    }
}
