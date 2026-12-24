using UnityEngine;

namespace UnityEditor.U2D.Animation
{
    internal class CharacterGroupCache : SkinningObject
    {
        public int parentGroup;

        [SerializeField]
        private bool m_IsVisible = true;

        [SerializeField]
        private int m_Order;
    }
}
