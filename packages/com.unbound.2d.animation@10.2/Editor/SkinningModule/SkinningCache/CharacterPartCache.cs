using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Animation
{
    internal class CharacterPartCache : TransformCache
    {
        [SerializeField]
        private SpriteCache m_Sprite;

        [SerializeField]
        private List<BoneCache> m_Bones = new List<BoneCache>();

        [SerializeField]
        private bool m_IsVisible = true;

        [SerializeField]
        private int m_ParentGroup;

        [SerializeField]
        private int m_Order;
    }
}
